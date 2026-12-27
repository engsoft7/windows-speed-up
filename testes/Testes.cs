using System;
using System.Diagnostics;
using System.Threading;
using UltraOptimizer;

// Compilado junto com UltraIA.cs. Sai com 1 se algo falhar.
static class Testes
{
    static int falhas = 0;

    static void Confere(string nome, bool certo)
    {
        Console.WriteLine((certo ? "ok      " : "FALHOU  ") + nome);
        if (!certo) falhas++;
    }

    static RECT R(int e, int t, int d, int b)
    {
        RECT r = new RECT();
        r.Left = e; r.Top = t; r.Right = d; r.Bottom = b;
        return r;
    }

    static Process Abrir()
    {
        ProcessStartInfo i = new ProcessStartInfo("ping", "-n 60 127.0.0.1");
        i.UseShellExecute = false;
        i.RedirectStandardOutput = true;
        Process p = Process.Start(i);
        Thread.Sleep(500);
        return p;
    }

    static int Main()
    {
        RECT tela = R(0, 0, 1920, 1080);
        RECT segunda = R(1920, 0, 3840, 1080);
        Confere("jogo em tela cheia", Regras.TelaCheia(tela, tela, "UnityWndClass", false));
        Confere("jogo no segundo monitor", Regras.TelaCheia(segunda, segunda, "UnityWndClass", false));
        Confere("area de trabalho nao conta", !Regras.TelaCheia(tela, tela, "Progman", false));
        Confere("papel de parede nao conta", !Regras.TelaCheia(tela, tela, "WorkerW", false));
        Confere("janela maximizada nao conta", !Regras.TelaCheia(R(-8, -8, 1928, 1088), tela, "Notepad", true));
        Confere("janela comum nao conta", !Regras.TelaCheia(R(100, 100, 900, 700), tela, "Notepad", false));
        Confere("audio do Windows intocavel", Regras.Intocavel("audiodg") && !Regras.Intocavel("chrome"));

        Process a = Abrir(), b = Abrir();
        try
        {
            a.PriorityClass = ProcessPriorityClass.BelowNormal;
            IntPtr nucleos = a.ProcessorAffinity;
            Controle c = new Controle();

            c.Restringir(a);
            a.Refresh();
            Confere("restringe", a.PriorityClass == ProcessPriorityClass.Idle && a.ProcessorAffinity == (IntPtr)1);
            c.Restringir(a);
            c.RestaurarTodos();
            a.Refresh();
            Confere("volta ao que era", a.PriorityClass == ProcessPriorityClass.BelowNormal && a.ProcessorAffinity == nucleos);

            c.Priorizar(a.Id);
            a.Refresh();
            Confere("prioriza o que esta em foco", a.PriorityClass == ProcessPriorityClass.High);
            c.Priorizar(b.Id);
            a.Refresh(); b.Refresh();
            Confere("quem perde o foco volta ao normal", a.PriorityClass == ProcessPriorityClass.BelowNormal
                && b.PriorityClass == ProcessPriorityClass.High);

            c.Restringir(a);
            c.Restringir(b);
            b.Refresh();
            Confere("nao restringe o que esta em foco", b.PriorityClass == ProcessPriorityClass.High);
            c.Priorizar(a.Id);
            a.Refresh();
            Confere("solta o restrito que ganha foco", a.PriorityClass == ProcessPriorityClass.High && a.ProcessorAffinity == nucleos);
        }
        finally
        {
            a.Kill();
            b.Kill();
        }
        return falhas == 0 ? 0 : 1;
    }
}
