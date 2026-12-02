using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace WinUdateDiag
{
    /// <summary>
    /// Retrieves the effective Delivery Optimization configuration and policy providers.
    /// </summary>
    public static class DeliveryOptimizationConfiguration
    {
        public static List<string> GetSettings(out string errorMessage)
        {
            var settings = new List<string>();
            errorMessage = null;

            try
            {
                string powerShellPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                    @"System32\WindowsPowerShell\v1.0\powershell.exe");

                string command = "$config = Get-DOConfig -ErrorAction Stop; " +
                    "foreach ($property in $config.PSObject.Properties) { " +
                    "[Console]::Out.WriteLine($property.Name + [char]9 + [string]$property.Value) }";

                var startInfo = new ProcessStartInfo
                {
                    FileName = powerShellPath,
                    Arguments = "-NoLogo -NoProfile -NonInteractive -OutputFormat Text -Command \"" + command + "\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using (var process = Process.Start(startInfo))
                {
                    if (process == null)
                    {
                        errorMessage = "Could not start Windows PowerShell";
                        return settings;
                    }

                    string standardOutput = process.StandardOutput.ReadToEnd();
                    string standardError = process.StandardError.ReadToEnd();

                    if (!process.WaitForExit(30000))
                    {
                        try
                        {
                            process.Kill();
                        }
                        catch (InvalidOperationException)
                        {
                            // The process exited while the timeout was being handled.
                        }

                        errorMessage = "Timed out while retrieving Delivery Optimization configuration";
                        return settings;
                    }

                    if (process.ExitCode != 0)
                    {
                        errorMessage = string.IsNullOrWhiteSpace(standardError)
                            ? $"Get-DOConfig exited with code {process.ExitCode}"
                            : standardError.Trim();
                        return settings;
                    }

                    using (var reader = new StringReader(standardOutput))
                    {
                        string line;
                        while ((line = reader.ReadLine()) != null)
                        {
                            int separatorIndex = line.IndexOf('\t');
                            if (separatorIndex <= 0)
                                continue;

                            string name = line.Substring(0, separatorIndex).Trim();
                            string value = line.Substring(separatorIndex + 1).Trim();
                            settings.Add($"{name} = {(string.IsNullOrEmpty(value) ? "(not set)" : value)}");
                        }
                    }

                    if (settings.Count == 0)
                    {
                        errorMessage = "Get-DOConfig returned no configuration settings";
                    }
                }
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }

            return settings;
        }
    }
}
