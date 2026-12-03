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

            string command = "$config = Get-DOConfig -ErrorAction Stop; " +
                "foreach ($property in $config.PSObject.Properties) { " +
                "[Console]::Out.WriteLine($property.Name + [char]9 + [string]$property.Value) }";

            if (!TryRunPowerShellCommand(command, 30000, out string standardOutput, out errorMessage))
            {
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

            return settings;
        }

        public static List<DeliveryOptimizationJobStatus> GetCurrentJobStatus(out string errorMessage)
        {
            var jobs = new List<DeliveryOptimizationJobStatus>();
            errorMessage = null;

            string command =
                "$jobs = Get-DeliveryOptimizationStatus -ErrorAction Stop | " +
                "Select-Object FileId, SourceURL, Status, DownloadDuration, DownloadMode, BytesFromPeers, BytesFromHTTP, BytesFromLanPeers, BytesFromGroupPeers, BytesFromInternetPeers; " +
                "foreach ($job in $jobs) { " +
                "[Console]::Out.WriteLine(([string]$job.FileId) + [char]9 + ([string]$job.SourceURL) + [char]9 + ([string]$job.Status) + [char]9 + ([string]$job.DownloadDuration) + [char]9 + ([string]$job.DownloadMode) + [char]9 + ([string]$job.BytesFromPeers) + [char]9 + ([string]$job.BytesFromHTTP) + [char]9 + ([string]$job.BytesFromLanPeers) + [char]9 + ([string]$job.BytesFromGroupPeers) + [char]9 + ([string]$job.BytesFromInternetPeers)); }";

            if (!TryRunPowerShellCommand(command, 30000, out string standardOutput, out errorMessage))
            {
                return jobs;
            }

            using (var reader = new StringReader(standardOutput))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    var fields = line.Split('\t');
                    if (fields.Length < 10)
                        continue;

                    jobs.Add(new DeliveryOptimizationJobStatus
                    {
                        FileId = fields[0],
                        SourceURL = fields[1],
                        Status = fields[2],
                        DownloadDuration = fields[3],
                        DownloadMode = fields[4],
                        BytesFromPeers = fields[5],
                        BytesFromHTTP = fields[6],
                        BytesFromLanPeers = fields[7],
                        BytesFromGroupPeers = fields[8],
                        BytesFromInternetPeers = fields[9]
                    });
                }
            }

            return jobs;
        }

        private static bool TryRunPowerShellCommand(string command, int timeoutMilliseconds, out string standardOutput, out string errorMessage)
        {
            standardOutput = string.Empty;
            errorMessage = null;

            try
            {
                string powerShellPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                    @"System32\WindowsPowerShell\v1.0\powershell.exe");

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
                        return false;
                    }

                    standardOutput = process.StandardOutput.ReadToEnd();
                    string standardError = process.StandardError.ReadToEnd();

                    if (!process.WaitForExit(timeoutMilliseconds))
                    {
                        try
                        {
                            process.Kill();
                        }
                        catch (InvalidOperationException)
                        {
                            // The process exited while the timeout was being handled.
                        }

                        errorMessage = "Timed out while retrieving Delivery Optimization information";
                        return false;
                    }

                    if (process.ExitCode != 0)
                    {
                        errorMessage = string.IsNullOrWhiteSpace(standardError)
                            ? $"Delivery Optimization PowerShell command exited with code {process.ExitCode}"
                            : standardError.Trim();
                        return false;
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }
    }

    public class DeliveryOptimizationJobStatus
    {
        public string FileId { get; set; }
        public string SourceURL { get; set; }
        public string Status { get; set; }
        public string DownloadDuration { get; set; }
        public string DownloadMode { get; set; }
        public string BytesFromPeers { get; set; }
        public string BytesFromHTTP { get; set; }
        public string BytesFromLanPeers { get; set; }
        public string BytesFromGroupPeers { get; set; }
        public string BytesFromInternetPeers { get; set; }
    }
}
