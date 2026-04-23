using Device.Core.Interfaces;
using Device.Core.Models;
using Device.Core.SDK.Bioslim10;
using M_One_IO.Model;
using M_ONE_IO_service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileSystemGlobbing;
using Org.BouncyCastle.Utilities.Encoders;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using System;
using System.Buffers.Text;
using System.Diagnostics.Eventing.Reader;
using System.Reflection;
using System.Text.Json.Nodes;
using TesseractOCR.Renderers;
using static OpenCvSharp.Stitcher;

namespace M_One_IO
{
    public class FingerprintService_Bridge
    {
        private readonly IFingerPrintService? _sdkService;
        private readonly List<(int fingerindex, int _capturemode, byte[] template)> _currentEnrollTemplates = new();
        private readonly List<(bool success, int UserId, int Fingerindex, byte[] templateimage)> _currentSearch = new();
        private List<FingerprintFingerResult> _capturedFingers = new();
        private readonly IServiceScopeFactory _scopeFactory;
        private byte[] _latestPreviewFrame;
        private readonly object _lock = new object();
        public enum FingerMode
        {
            LeftFinger = 0,
            RightFinger = 1,
            BothThumb = 2,
            OneFinger = 3,
            Roll = 4,
            TenFinger = 5
        }
        public FingerprintService_Bridge(IFingerPrintService sdkService, IServiceScopeFactory scopeFactory)
        {
            _sdkService = sdkService;
            _scopeFactory = scopeFactory;
            RegisteredEvents();
        }
        private void RegisteredEvents()
        {
            _sdkService.PreviewFrameUpdated += frame =>
            {
                var base64 = RawToByte(frame.ImageBytes, frame.Width, frame.Height);
                lock (_lock)
                {

                    _latestPreviewFrame = base64;
                }
            };

            _sdkService.FingerCaptured += finger =>
            {
                _capturedFingers.Add(finger);
                var base64 = RawToByte(finger.ImageBytes, finger.Width, finger.Height);
            };

            _sdkService.FingerEnrollTemplated += template =>
            {
                _currentEnrollTemplates.Add((template.FingerIndex, template.CaptureMode, template.TemplateBytes));
                var base64 = Convert.ToBase64String(template.TemplateBytes);
            };

            _sdkService.FingerVerified += result =>
            {

            };

            _sdkService.FingerSearchCompleted += result =>
            {
                _currentSearch.Add((result.Found, result.UserId, result.FingerIndex, result.TemplateBytes));
            };

        }
        public Task<DeviceResult> OpenDeviceAsync()
        {
            return Task.FromResult(_sdkService.OpenDevice());
        }

        public Task<DeviceResult> CloseDeviceAsync()
        {
            return Task.FromResult(_sdkService.CloseDevice());
        }

        public Task<DeviceResult> StartCaptureAsync(int mode, int missingFinger)
        {
            try
            {
                if (mode == (int)FingerMode.TenFinger)
                {
                    return Task.FromResult(
                        DeviceResult.Fail(-1, "StartCapture tidak mendukung TenFinger mode"));
                }

                _sdkService.start_video(mode, missingFinger);

                return Task.FromResult(DeviceResult.Ok(0, "Capture started"));
            }
            catch (Exception ex)
            {
                return Task.FromResult(
                    DeviceResult.Fail(-1, "StartCapture failed: " + ex.Message));
            }
        }
        public Task<DeviceResult> StopCaptureAsync()
        {
            _sdkService.CancelCapture();
            return Task.FromResult(DeviceResult.Ok(0, "Capture stopped"));
        }
        int indexi = 1;
        public async Task<object> StartEnrolldbAsync(int captureType, int missingFinger, int featureFormat, int UserId)
        {
            try
            {
                if (captureType == (int)FingerMode.OneFinger)
                {
                    return new { success = false, message = "Enroll tidak mendukung mode Onefinger", templates = (object)null };
                }

                _currentEnrollTemplates.Clear();
                _capturedFingers.Clear();

                var result = await _sdkService.StartEnrollAsync(
                    indexi++,
                    captureType,
                    missingFinger,
                    featureFormat);

                if (!result.Success)
                {
                    return new { success = false, message = result.Message, templates = (object)null };
                }
                Console.WriteLine($"Templates: {_currentEnrollTemplates.Count}");
                Console.WriteLine($"Captured: {_capturedFingers.Count}");

                for (int i = 0; i < _currentEnrollTemplates.Count; i++)
                {
                    AppDbContext.InsertFingerPrint(
                        UserId,
                        _currentEnrollTemplates[i].template,
                        RawToByte(_capturedFingers[i].ImageBytes, _capturedFingers[i].Width, _capturedFingers[i].Height),
                        _currentEnrollTemplates[i].fingerindex,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                }
                return new { success = true, message = "Enroll success", templates = _capturedFingers[0].ImageBytes };//Convert.ToBase64String(
            }
            catch (Exception ex)
            {
                return new { success = false, message = ex.Message, templates = (object)null, fingerindex = -1, capturemode = -1 };
            }
        }
        public async Task<object> VerifyAsyncdb(int nCapturetype, int missingFinger, int ifeatureformat)
        {
            _currentSearch.Clear();
            _capturedFingers.Clear();
            List<FingerPrintRecord> finger_match = AppDbContext.GetFinger();

            int count = finger_match.Count;
            int templateSize = 1024;
            var json = new JsonObject { };

            byte[] galleryBuffer = new byte[count * templateSize];
            for (int i = 0; i < count; i++)
            {
                var template = finger_match[i].ImageTemplate;
                //Console.WriteLine(template.Length);
                if (template.Length != templateSize)
                    throw new Exception($"Invalid template size at index {i}");

                Buffer.BlockCopy(template, 0, galleryBuffer, i * templateSize, templateSize);
            }
            //Console.WriteLine("DB TOTAL FINGER :" + finger_match.Count);
            var res = await _sdkService.StartmultiSearchdbAsync(galleryBuffer, nCapturetype, missingFinger, ifeatureformat, finger_match.Count);
            if (res.Success)
            {

                Console.WriteLine("code: " + res.search_code);
                for (int a = 0; a < finger_match.Count; a++)
                {
                    Console.WriteLine("match: " + a);
                    Console.WriteLine("name: " + finger_match[a].Name);
                    if ((res.search_code - 1) == a)
                    {
                        //Console.WriteLine("panjang currentsearch: "+_currentSearch.Count);
                        int score = _sdkService.Fingerverify_score(ifeatureformat, finger_match[a].ImageTemplate, _currentSearch[_currentSearch.Count - 1].templateimage);
                        Console.WriteLine("score matching : " + score);


                        json = new JsonObject
                        {
                            ["Id"] = finger_match[a].Id,
                            ["UserID"] = finger_match[a].UserID,
                            ["Name"] = finger_match[a].Name,
                            ["Address"] = finger_match[a].Address,
                            ["Date"] = finger_match[a].Date,
                            ["Image"] = Convert.ToBase64String(finger_match[a].Image)
                        };
                        break;
                    }
                }
            }

            return json;
        }

        public Task<DeviceResult> SearchAsync(int nCaptureType, int missingFinger, int ifeatureformat)
        {
            try
            {
                _sdkService.Start_SearchAsync(nCaptureType, missingFinger, ifeatureformat);
                return Task.FromResult(DeviceResult.Ok(0, "Search started"));
            }
            catch (Exception ex)
            {
                return Task.FromResult(DeviceResult.Fail(-1, "Search failed: " + ex.Message));
            }
        }
        public byte[] GetLatestPreview()
        {
            lock (_lock)
            {
                return _latestPreviewFrame;
            }
        }

        public List<FingerprintFingerResult> GetCapturedFingers()
        {
            return _capturedFingers;
        }

        public void ClearCapturedFingers()
        {
            _capturedFingers.Clear();
        }

        public Task<DeviceResult> StartVideoAsync(int mode, int missingFinger)
        {

            _sdkService.start_video(mode, missingFinger);

            return Task.FromResult(DeviceResult.Ok(0, "Capture started"));

        }
        public class temp_enroll
        {
            public bool success { get; set; }
            public int code_result { get; set; }
            public string message { get; set; }
            public List<string> templates { get; set; }
            public int fingerindex { get; set; }
            public int capturemode { get; set; }
        }
        private byte[] RawToByte(byte[] raw, int width, int height)
        {
            byte[] adjusted = new byte[raw.Length];

            for (int i = 0; i < raw.Length; i++)
            {
                int bright = raw[i] + 30;
                if (bright > 255) bright = 255;
                adjusted[i] = (byte)bright;
            }

            try
            {
                if (width == 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(width), "Parameter must be greater than 0");
                }

                using var image = Image.LoadPixelData<SixLabors.ImageSharp.PixelFormats.L8>(adjusted, width, height);
                using var ms = new MemoryStream();
                image.SaveAsBmp(ms);
                return ms.ToArray();
            }

            catch (ArgumentOutOfRangeException ex)
            {
                // Handling the error
                Console.WriteLine($"Error: {ex.Message}");
                return Array.Empty<byte>(); // Return an empty byte array in case of error
            }

        }
    }
}
