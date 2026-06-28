using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace DockerBosun.Host
{
    /// <summary>Runs an external process and captures its output.</summary>
    public static class ProcessRunner
    {
        public sealed record ProcessResult(int ExitCode, string StdOut, string StdErr);

        public static async Task<ProcessResult> RunAsync(
            string fileName,
            string[] arguments,
            string? workingDirectory,
            CancellationToken ct)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = fileName,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            foreach (string argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            if (!string.IsNullOrEmpty(workingDirectory))
            {
                startInfo.WorkingDirectory = workingDirectory;
            }

            using Process process = new Process { StartInfo = startInfo };
            process.Start();

            Task<string> stdOutTask = process.StandardOutput.ReadToEndAsync(ct);
            Task<string> stdErrTask = process.StandardError.ReadToEndAsync(ct);
            try
            {
                await process.WaitForExitAsync(ct);
            }
            catch (System.OperationCanceledException)
            {
                if (!process.HasExited)
                {
                    process.Kill(true);
                }

                throw;
            }

            string stdOut = await stdOutTask;
            string stdErr = await stdErrTask;
            return new ProcessResult(process.ExitCode, stdOut, stdErr);
        }
    }
}
