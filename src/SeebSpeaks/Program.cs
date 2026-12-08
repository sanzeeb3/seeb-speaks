using System;
using System.Threading;
using System.Windows.Forms;

namespace SeebSpeaks;

internal static class Program
{
    // A single mutex keeps only one copy of Seeb Speaks running at a time.
    private static Mutex? _singleInstance;

    [STAThread]
    private static void Main()
    {
        _singleInstance = new Mutex(initiallyOwned: true, "SeebSpeaks.SingleInstance", out bool isNew);
        if (!isNew)
        {
            MessageBox.Show(
                "Seeb Speaks is already running. Look for its icon in the system tray.",
                "Seeb Speaks",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());

        GC.KeepAlive(_singleInstance);
    }
}
