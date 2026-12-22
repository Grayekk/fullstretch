using System.Windows;

namespace FullStretch;

public partial class App : Application
{
    static Mutex? single;

    protected override void OnStartup(StartupEventArgs e)
    {
        single = new Mutex(false, "FullStretch.SingleInstance");
        bool mine;
        // Chwila czekania obsługuje ponowne uruchomienie jako administrator.
        try { mine = single.WaitOne(3000); } catch (AbandonedMutexException) { mine = true; }
        if (!mine)
        {
            MessageBox.Show("Program jest już uruchomiony.", "FullStretch");
            Environment.Exit(0);
        }
        base.OnStartup(e);
    }
}
