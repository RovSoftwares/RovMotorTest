namespace RovMotorTest.App;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Goster(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
            {
                Goster(ex);
            }
        };

        Application.Run(new AnaForm());
    }

    private static void Goster(Exception ex)
    {
        try
        {
            MessageBox.Show(
                $"Beklenmeyen bir hata oluştu:\n\n{ex.Message}",
                "ROV Motor Test",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        catch
        {
        }
    }
}
