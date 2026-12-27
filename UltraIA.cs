using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace UltraOptimizer
{
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    /// <summary>Decisões que não dependem do Windows, para poderem ser testadas.</summary>
    public static class Regras
    {
        // Processos do Windows em que o programa não mexe
        static readonly string[] Intocaveis = {
            "explorer", "dwm", "svchost", "System", "Idle", "smss", "csrss", "wininit",
            "services", "lsass", "winlogon", "Taskmgr", "SearchIndexer", "audiodg"
        };

        // A área de trabalho e a barra de tarefas também ocupam a tela inteira
        static readonly string[] JanelasDoWindows = { "Progman", "WorkerW", "Shell_TrayWnd" };

        public static bool Intocavel(string nome)
        {
            return Array.IndexOf(Intocaveis, nome) != -1;
        }

        public static bool TelaCheia(RECT janela, RECT monitor, string classe, bool temBarraDeTitulo)
        {
            // Janela maximizada tem barra de título; jogo em tela cheia não tem
            if (temBarraDeTitulo || Array.IndexOf(JanelasDoWindows, classe) != -1) return false;
            return janela.Left <= monitor.Left && janela.Top <= monitor.Top
                && janela.Right >= monitor.Right && janela.Bottom >= monitor.Bottom;
        }
    }

    /// <summary>Muda prioridade e núcleos dos processos e lembra como cada um estava.</summary>
    public class Controle
    {
        class Original
        {
            public DateTime Inicio;
            public ProcessPriorityClass Prioridade;
            public IntPtr Nucleos;
        }

        readonly Dictionary<int, Original> originais = new Dictionary<int, Original>();
        readonly int eu = Process.GetCurrentProcess().Id;
        int emFoco = -1;

        // Processo protegido ou que já fechou nega o acesso: aí não há o que fazer
        static void Tentar(Action acao)
        {
            try { acao(); } catch { }
        }

        void Guardar(Process p)
        {
            Original o;
            // O Windows reaproveita números de processo, por isso confere o início
            if (originais.TryGetValue(p.Id, out o) && o.Inicio == p.StartTime) return;
            originais[p.Id] = new Original {
                Inicio = p.StartTime, Prioridade = p.PriorityClass, Nucleos = p.ProcessorAffinity
            };
        }

        public void Restaurar(int pid)
        {
            Original o;
            if (!originais.TryGetValue(pid, out o)) return;
            originais.Remove(pid);
            Tentar(delegate {
                using (Process p = Process.GetProcessById(pid))
                {
                    if (p.StartTime != o.Inicio) return;
                    p.PriorityClass = o.Prioridade;
                    p.ProcessorAffinity = o.Nucleos;
                }
            });
        }

        public void RestaurarTodos()
        {
            foreach (int pid in new List<int>(originais.Keys))
                if (pid != emFoco) Restaurar(pid);
        }

        public void Priorizar(int pid)
        {
            if (pid == emFoco) return;
            Restaurar(emFoco);
            Restaurar(pid);
            emFoco = pid;
            Tentar(delegate {
                using (Process p = Process.GetProcessById(pid))
                {
                    if (pid == eu || Regras.Intocavel(p.ProcessName)) return;
                    ProcessPriorityClass atual = p.PriorityClass;
                    if (atual == ProcessPriorityClass.High || atual == ProcessPriorityClass.RealTime) return;
                    Guardar(p);
                    p.PriorityClass = ProcessPriorityClass.High;
                }
            });
        }

        public void Restringir(Process p)
        {
            Tentar(delegate {
                if (p.Id == emFoco || p.Id == eu || Regras.Intocavel(p.ProcessName)) return;
                Guardar(p);
                p.PriorityClass = ProcessPriorityClass.Idle;
                p.ProcessorAffinity = (IntPtr)1;
            });
        }

        public void RestringirOsOutros()
        {
            foreach (Process p in Process.GetProcesses())
                using (p) Restringir(p);
        }
    }

    public class Program
    {
        [StructLayout(LayoutKind.Sequential)]
        struct MONITORINFO
        {
            public int Tamanho;
            public RECT Monitor;
            public RECT AreaUtil;
            public uint Opcoes;
        }

        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true)]
        static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("winmm.dll", EntryPoint = "timeBeginPeriod")]
        static extern uint TimeBeginPeriod(uint uMilliseconds);

        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        static extern IntPtr MonitorFromWindow(IntPtr hWnd, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        const uint MONITOR_DEFAULTTONEAREST = 2;
        const int GWL_STYLE = -16;
        const int WS_CAPTION = 0x00C00000;

        static bool EmTelaCheia(IntPtr hwnd)
        {
            RECT janela;
            MONITORINFO monitor = new MONITORINFO();
            monitor.Tamanho = Marshal.SizeOf(typeof(MONITORINFO));
            if (!GetWindowRect(hwnd, out janela)) return false;
            if (!GetMonitorInfo(MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST), ref monitor)) return false;

            StringBuilder classe = new StringBuilder(64);
            GetClassName(hwnd, classe, classe.Capacity);
            bool titulo = (GetWindowLong(hwnd, GWL_STYLE) & WS_CAPTION) == WS_CAPTION;
            return Regras.TelaCheia(janela, monitor.Monitor, classe.ToString(), titulo);
        }

        static void Main(string[] args)
        {
            // Duas cópias abertas guardariam como "original" o que a outra mudou
            bool primeira;
            using (Mutex unica = new Mutex(true, "UltraOptimizer-engsoft7", out primeira))
            {
                if (!primeira) return;
                TimeBeginPeriod(1);

                Controle controle = new Controle();
                bool estavaEmTelaCheia = false;

                while (true)
                {
                    try
                    {
                        IntPtr hwnd = GetForegroundWindow();
                        uint pid = 0;
                        if (hwnd != IntPtr.Zero) GetWindowThreadProcessId(hwnd, out pid);
                        if (pid > 0)
                        {
                            controle.Priorizar((int)pid);

                            bool telaCheia = EmTelaCheia(hwnd);
                            if (telaCheia && !estavaEmTelaCheia) controle.RestringirOsOutros();
                            if (!telaCheia && estavaEmTelaCheia) controle.RestaurarTodos();
                            estavaEmTelaCheia = telaCheia;
                        }
                    }
                    catch { }

                    // Fora do try: um erro repetido não pode virar um laço sem pausa
                    Thread.Sleep(1500);
                }
            }
        }
    }
}
