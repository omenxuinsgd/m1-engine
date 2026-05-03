using System.Diagnostics;
using M_ONE_IO_service;
using Microsoft.AspNetCore.Mvc;

namespace M_One_IO.Controllers
{
    [ApiController]
    [Route("api/scanner_t10k")]
    public class Thalles_Scanner : ControllerBase
    {
        private string paths_str = @"C:\M-one-thaless\Debug";
        private void DeleteIfExists(string name)
        {
            string p = Path.Combine(paths_str, name);

            if (System.IO.File.Exists(p))
                System.IO.File.Delete(p);
        }

        [HttpGet("scanner_finish")]
        public IActionResult Stop()
        {
            return Ok("scanner_finish success");
        }
        private static Process _scannerProcess;
        private static readonly object _lock = new object();
        public static void ForceKillScanner()
        {
            try
            {
                lock (_lock)
                {
                    if (_scannerProcess != null)
                    {
                        if (!_scannerProcess.HasExited)
                        {
                            _scannerProcess.Kill(true);
                            _scannerProcess.WaitForExit(3000);
                        }

                        _scannerProcess.Dispose();
                        _scannerProcess = null;
                    }
                }

                // extra fallback by name
                foreach (var p in Process.GetProcessesByName("HLTunnelExample.NET-2k10"))
                {
                    try
                    {
                        p.Kill();
                    }
                    catch { }
                }
            }
            catch { }
        }

        [HttpGet("scanner_start")]
        public IActionResult Start()
        {
            lock (_lock)
            {
                if (_scannerProcess != null && !_scannerProcess.HasExited)
                {
                    return Ok("Scanner service already running");
                }

                string exePath = @"C:\M-one-thaless\Debug\HLTunnelExample.NET-2k10.exe";

                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = exePath,
                    WorkingDirectory = Path.GetDirectoryName(exePath),
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                _scannerProcess = new Process();
                _scannerProcess.StartInfo = psi;
                _scannerProcess.EnableRaisingEvents = true;

                _scannerProcess.OutputDataReceived += (s, e) =>
                {
                    if (e.Data != null)
                    {
                        try
                        {
                            DeleteIfExists("LIGHT_UV.JPG");
                            DeleteIfExists("LIGHT_VIS.JPG");
                            DeleteIfExists("CD_SCDG2_PHOTO.JPG");
                            DeleteIfExists("CD_IMAGEPHOTO.JPG");
                            Console.WriteLine("Deleted old files");

                        }catch (Exception ex){

                            Console.WriteLine(ex.Message);
                        }

                        /*string filePath_uv = Path.Combine(paths_str, "LIGHT_UV.jpg");
                        string filePath_vis = Path.Combine(paths_str, "LIGHT_VIS.jpg");
                        string filePath_cd = Path.Combine(paths_str, "CD_SCDG2_PHOTO.jpg");
                        string filePath_ip = Path.Combine(paths_str, "CD_IMAGEPHOTO.jpg");

                        if (System.IO.File.Exists(filePath_uv)) System.IO.File.Delete(filePath_uv);
                        if (System.IO.File.Exists(filePath_vis)) System.IO.File.Delete(filePath_vis);
                        if (System.IO.File.Exists(filePath_cd)) System.IO.File.Delete(filePath_cd);
                        if (System.IO.File.Exists(filePath_ip)) System.IO.File.Delete(filePath_ip);*/
                    }
                };

                _scannerProcess.ErrorDataReceived += (s, e) =>
                {
                    if (e.Data != null)
                        Console.WriteLine("ERROR: " + e.Data);
                };

                _scannerProcess.Exited += (s, e) =>
                {
                    lock (_lock)
                    {
                        _scannerProcess.Dispose();
                        _scannerProcess = null;
                    }
                };

                _scannerProcess.Start();
                _scannerProcess.BeginOutputReadLine();
                _scannerProcess.BeginErrorReadLine();

                return Ok("Scanner service started");
            }
        }

        [HttpGet("Data_mrz_nfc")]
        public IActionResult GetMrz1()
        {
            string filePath = Path.Combine(paths_str, "output.txt");

            foreach (var line in System.IO.File.ReadLines(filePath))
            {
                var parts = line.Split('|', 2);

                if (parts[0] == "CD_SCDG1_CODELINE_DATA")
                    return Ok(new { parsed = parts[1] });
            }
            return NotFound("No valid data found");
        }
        [HttpGet("Data_mrz_ocr")]
        public IActionResult GetMrz2()
        {
            string filePath = Path.Combine(paths_str, "output.txt");

            foreach (var line in System.IO.File.ReadLines(filePath))
            {
                var parts = line.Split('|', 2);

                if (parts[0] == "CD_CODELINE_DATA")
                    return Ok(new { parsed = parts[1] });
            }

            return NotFound("No valid data found");
        }

        [HttpGet("Img_uv")]
        public IActionResult Get_UV_img()
        {
            string filePath = Path.Combine(paths_str, "LIGHT_UV.jpg");

            if (!System.IO.File.Exists(filePath))
                return NotFound("Image not found");

            return PhysicalFile(filePath, "image/jpeg");
        }

        [HttpGet("Img_rgb")]
        public IActionResult Get_RGB_img()
        {
            string filePath = Path.Combine(paths_str, "LIGHT_VIS.jpg");

            if (!System.IO.File.Exists(filePath))
                return NotFound("Image not found");

            return PhysicalFile(filePath, "image/jpeg");
        }

        [HttpGet("Img_nfc")]
        public IActionResult Get_NFC_img()
        {
            string filePath = Path.Combine(paths_str, "CD_SCDG2_PHOTO.jpg");

            if (!System.IO.File.Exists(filePath))
                return NotFound("Image not found");

            return PhysicalFile(filePath, "image/jpeg");
        }

        [HttpGet("Img_ocr")]
        public IActionResult Get_ocr_img()
        {
            string filePath = Path.Combine(paths_str, "CD_IMAGEPHOTO.jpg");

            if (!System.IO.File.Exists(filePath))
                return NotFound("Image not found");

            return PhysicalFile(filePath, "image/jpeg");
        }

    }
}
