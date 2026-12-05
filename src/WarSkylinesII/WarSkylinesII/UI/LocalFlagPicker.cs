using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace WarSkylinesII.UI
{
	internal static class LocalFlagPicker
	{
		internal struct Result
		{
			internal int Session;

			internal string Path;
		}

		private static readonly ConcurrentQueue<Result> Results = new ConcurrentQueue<Result>();

		private static int _open;

		private const string PickerScript = "\n$ErrorActionPreference = 'Stop'\nAdd-Type -AssemblyName System.Windows.Forms\n$dialog = New-Object System.Windows.Forms.OpenFileDialog\ntry {\n    $dialog.Title = 'Select flag - recommended 512 x 320 pixels, under 1 MB'\n    $dialog.Filter = 'Flag images (PNG, JPG)|*.png;*.jpg;*.jpeg'\n    $dialog.CheckFileExists = $true\n    $dialog.Multiselect = $false\n    $dialog.RestoreDirectory = $true\n    if ($dialog.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK) {\n        [Console]::Write([Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($dialog.FileName)))\n    }\n} finally { $dialog.Dispose() }\n";

		internal static void Open(int session)
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT || Interlocked.CompareExchange(ref _open, 1, 0) != 0)
			{
				return;
			}
			try
			{
				Thread thread = new Thread(() =>
				{
					Run(session);
				});
				thread.IsBackground = true;
				thread.Start();
			}
			catch (Exception ex)
			{
				Interlocked.Exchange(ref _open, 0);
				WarLog.Warn("FLAG PICKER: Could not start helper. Paste the flag path instead. " + ex.Message);
			}
		}

		private static void Run(int session)
		{
			try
			{
				string fileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell\\v1.0\\powershell.exe");
				ProcessStartInfo startInfo = new ProcessStartInfo
				{
					FileName = fileName,
					Arguments = "-NoLogo -NoProfile -STA -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes("\n$ErrorActionPreference = 'Stop'\nAdd-Type -AssemblyName System.Windows.Forms\n$dialog = New-Object System.Windows.Forms.OpenFileDialog\ntry {\n    $dialog.Title = 'Select flag - recommended 512 x 320 pixels, under 1 MB'\n    $dialog.Filter = 'Flag images (PNG, JPG)|*.png;*.jpg;*.jpeg'\n    $dialog.CheckFileExists = $true\n    $dialog.Multiselect = $false\n    $dialog.RestoreDirectory = $true\n    if ($dialog.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK) {\n        [Console]::Write([Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($dialog.FileName)))\n    }\n} finally { $dialog.Dispose() }\n")),
					UseShellExecute = false,
					CreateNoWindow = true,
					WindowStyle = ProcessWindowStyle.Hidden,
					RedirectStandardOutput = true,
					RedirectStandardError = true
				};
				using Process process = new Process
				{
					StartInfo = startInfo
				};
				process.Start();
				Task<string> task = process.StandardOutput.ReadToEndAsync();
				process.StandardError.ReadToEndAsync();
				if (!process.WaitForExit(600000))
				{
					try
					{
						process.Kill();
					}
					catch
					{
					}
					WarLog.Warn("FLAG PICKER: Selection timed out; no flag changed.");
					return;
				}
				if (process.ExitCode != 0)
				{
					WarLog.Warn("FLAG PICKER: Helper could not open the dialog. Paste the flag path instead. Exit=" + process.ExitCode);
					return;
				}
				string text = task.GetAwaiter().GetResult().Trim();
				if (text.Length != 0)
				{
					if (text.Length > 8192)
					{
						throw new InvalidDataException("Unexpected picker response.");
					}
					string text2 = Encoding.UTF8.GetString(Convert.FromBase64String(text));
					if (!Path.IsPathRooted(text2) || text2.IndexOf('\0') >= 0)
					{
						throw new InvalidDataException("Invalid selected path.");
					}
					Results.Enqueue(new Result
					{
						Session = session,
						Path = text2
					});
				}
			}
			catch (Exception ex)
			{
				WarLog.Warn("FLAG PICKER: Helper failed; paste the flag path instead. " + ex.Message);
			}
			finally
			{
				Interlocked.Exchange(ref _open, 0);
			}
		}

		internal static bool TryTake(out Result result)
		{
			return Results.TryDequeue(out result);
		}
	}
}
