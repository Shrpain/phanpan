using System;
using PanbotWin.Presentation.Forms;

namespace PanbotWin.App
{
    /// <summary>
    /// Application entry point
    /// </summary>
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            System.Windows.Forms.Application.EnableVisualStyles();
            System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
            System.Windows.Forms.Application.Run(new MainForm());
        }
    }
}
