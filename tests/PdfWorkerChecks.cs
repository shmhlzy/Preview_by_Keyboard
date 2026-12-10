using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using TrackpadForceClick;

namespace KeyboardPeek
{
    internal static class PdfWorkerChecks
    {
        internal static int Run(string executable)
        {
            string folder = Path.Combine(Path.GetTempPath(), "KeyboardPeek-PDF-" + Guid.NewGuid().ToString("N"));
            string sample = Path.Combine(folder, "两页 sample.pdf");
            string invalid = Path.Combine(folder, "unreadable.pdf");
            Directory.CreateDirectory(folder);
            try
            {
                LocalPreviewChecks.WritePdfFixture(sample);
                File.WriteAllBytes(invalid, new byte[16]);
                // A renderer must work while the named tray instance already exists.
                using (var runningTray = new Mutex(false, @"Local\KeyboardPeek"))
                {
                    VerifyPage(Render(executable, sample, 0), 0, red: true);
                    VerifyPage(Render(executable, sample, 1), 1, red: false);
                    using (var input = OpenResponse(Render(executable, invalid, 0)))
                    {
                        Check(!input.ReadBoolean() && input.ReadByte() == (byte)LocalPreviewIssue.Unreadable,
                            "an unreadable file returns a reader error in the worker");
                    }
                }
                Console.WriteLine("Tray instance present: packaged PDF worker rendered both pages and reported an invalid file.");
                return 3;
            }
            finally
            {
                File.Delete(sample);
                File.Delete(invalid);
                Directory.Delete(folder);
            }
        }

        private static byte[] Render(string executable, string file, int index)
        {
            var start = new ProcessStartInfo(Path.GetFullPath(executable),
                "--trackpad-pdf-raster " + index + " 128 128 " + Preview.QuoteItemPath(file))
                { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
            using (var process = Process.Start(start))
            using (var buffer = new MemoryStream())
            {
                var copy = process.StandardOutput.BaseStream.CopyToAsync(buffer);
                try
                {
                    Check(process.WaitForExit(10000) && copy.Wait(1000) && process.ExitCode == 0,
                        "the packaged worker exits promptly with its output");
                    return buffer.ToArray();
                }
                finally
                {
                    if (!process.HasExited)
                    {
                        process.Kill();
                        process.WaitForExit(3000);
                    }
                }
            }
        }

        private static BinaryReader OpenResponse(byte[] response)
        {
            var input = new BinaryReader(new MemoryStream(response));
            if (response.Length >= 5 && input.ReadInt32() == 0x31504654) return input;
            input.Dispose();
            throw new InvalidDataException("Packaged executable did not return the PDF raster response.");
        }

        private static void VerifyPage(byte[] response, int index, bool red)
        {
            using (var input = OpenResponse(response))
            {
                Check(input.ReadBoolean() && input.ReadInt32() == index && input.ReadInt32() == 2, "the requested PDF page renders");
                int width = input.ReadInt32(), height = input.ReadInt32();
                Check(width > 0 && width <= 128 && height > 0 && height <= 128, "raster dimensions are bounded");
                byte[] pixels = input.ReadBytes(width * height * 4);
                Check(pixels.Length == width * height * 4, "page contains a full raster");
                int center = ((height / 2) * width + width / 2) * 4;
                Check(pixels[center + (red ? 2 : 0)] >= 225 && pixels[center + (red ? 0 : 2)] <= 35,
                    "raster pixels match the expected page");
            }
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}

namespace TrackpadForceClick
{
    internal static partial class LocalPreviewChecks
    {
        internal static void WritePdfFixture(string path) { WritePdf(path); }
    }
}
