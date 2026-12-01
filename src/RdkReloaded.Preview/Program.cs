using RdkReloaded.Experience;

namespace RdkReloaded.Preview;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new DashboardPreviewForm());
    }
}
