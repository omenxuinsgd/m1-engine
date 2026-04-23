
using M_One_IO;
using M_ONE_IO_service;
using Microsoft.AspNetCore.Mvc;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;

namespace M_One_Layer3.Controllers
{
    [ApiController]
    [Route("api/fingerprint")]
    public class FingerprintController : ControllerBase
    {
        private readonly FingerprintService_Bridge _bridge;
        private readonly Service_start _service;

        public FingerprintController(FingerprintService_Bridge bridge, Service_start service)
        {
            _bridge = bridge;
            _service = service;
        }

        [HttpPost("opendevice")]
        public async Task<IActionResult> OpenDevice()
        {
            if (!_service._IsOpen_fingerprint)
            { 
                var result = await _bridge.OpenDeviceAsync();
                _service._IsOpen_fingerprint = true;
                return Ok(result);
            }else{
                return Ok("Device already open");
            }
        }

        [HttpPost("closedevice")]
        public async Task<IActionResult> CloseDevice()
        {
            if (_service._IsOpen_fingerprint)
            {
                var result = await _bridge.CloseDeviceAsync();
                _service._IsOpen_fingerprint = false;
                return Ok(result);
            } else {
                return Ok("Device already open");
            }
        }

        [HttpPost("startcapture")]
        public async Task<IActionResult> StartCapture([FromBody] StartCaptureRequest body)
        {
            _bridge.ClearCapturedFingers();
            try
            {
                int mode = body.mode;
                int missing = body.nMissingFinger;
                var result = await _bridge.StartVideoAsync(mode, missing);
                return Ok(result);
            }catch (Exception ex){
                Console.WriteLine("[StartCapture Error] " + ex);
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpPost("stopcapture")]
        public async Task<IActionResult> StopCapture()
        {
            var result = await _bridge.StopCaptureAsync();
            return Ok(result);
        }

        [HttpPost("startenroll")]
        public async Task<IActionResult> StartEnroll([FromBody] EnrollRequest req)
        {
            var res = await _bridge.StopCaptureAsync();
            await Task.Delay(1000);
            _bridge.ClearCapturedFingers();
            var result = await _bridge.StartEnrolldbAsync(
                req.CaptureType,
                req.MissingFinger,
                req.FeatureFormat,
                req.UserId);
            return Ok(result);
        }

        [HttpPost("verify")]
        public async Task<IActionResult> Verify([FromBody] VerifyRequest req)
        {
            var res = await _bridge.StopCaptureAsync();
            await Task.Delay(1000);
            _bridge.ClearCapturedFingers();
            var result = await _bridge.VerifyAsyncdb(
                req.CaptureType,
                req.MissingFinger,
                req.FeatureFormat);
            return Ok(result);
        }


        [HttpGet("preview")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult GetPreview()
        {
            var img = _bridge.GetLatestPreview();

            if (img == null)
                return NotFound();

            return File(img, "image/bmp");
        }

        [HttpGet("finger-captured")]
        public IActionResult GetFingerCaptured()
        {
            var fingers = _bridge.GetCapturedFingers();

            if (fingers == null || !fingers.Any())
                return Ok(new List<object>());

            var result = fingers.Select(f => new
            {
                fingerIndex = f.FingerIndex,
                nfiq = f.Nfiq,
                image = RawToBmp(f.ImageBytes, f.Width, f.Height)
            });

            return Ok(result);
        }

        [HttpGet("fingerimage/{userId}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> finger_image(int userId)
        {
            var data = AppDbContext.GetBiometricFinger(userId);

            if (data == null || data.Count == 0)
                return NotFound("No data found");

            return Ok(data);
        }

        [HttpDelete("del_finger/{userId}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult delfinger(int userId)
        {
            AppDbContext.DeleteFingerPrint(userId);
            return Ok(new { message = "Delete success" });
        }
        public class EnrollRequest
        {
            public int UserId { get; set; }
            public int MissingFinger { get; set; }
            public int CaptureType { get; set; }
            public int FeatureFormat { get; set; }
        }


        public class StartCaptureRequest
        {
            public int mode { get; set; }
            public int nMissingFinger { get; set; }

        }

        public class VerifyRequest
        {
            public int CaptureType { get; set; }
            public int MissingFinger { get; set; }
            public int FeatureFormat { get; set; }

        }

        public class SearchRequest
        {
            public int CaptureType { get; set; }

            public int MissingFinger { get; set; }
            public int FeatureFormat { get; set; }
        }

        private string RawToBmp(byte[] raw, int width, int height)
        {
            // Boost brightness sederhana
            byte[] adjusted = new byte[raw.Length];

            for (int i = 0; i < raw.Length; i++)
            {
                int bright = raw[i] + 30;   // tambah brightness
                if (bright > 255) bright = 255;
                adjusted[i] = (byte)bright;
            }

            using var image = Image.LoadPixelData<L8>(adjusted, width, height);

            using var ms = new MemoryStream();
            image.SaveAsBmp(ms); // BMP format


            return Convert.ToBase64String(ms.ToArray());
        }
    }
}
