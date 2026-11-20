namespace omtplugin
{
    // Diagnostics go to OBS's log (Help > Log Files) as well as OMT's own file, so nothing has to be
    // hunted for on the machine that shows the problem.
    internal static class Log
    {
        private const int LogInfo = 300;

        public static void Write(string message, string source)
        {
            libomtnet.OMTLogging.Write(message, source);
            try
            {
                OBS.blog(LogInfo, "%s", "[" + source + "] " + message);
            }
            catch (System.Exception)
            {
            }
        }
    }
}
