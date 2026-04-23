using System.Drawing;
using System.Text;
using System.Text.Json.Nodes;
using M_ONE_IO_service;
using Microsoft.AspNetCore.Mvc;

namespace M_One_IO.Controllers
{

    [ApiController]
    [Route("api/palm")]
    public class PalmController : ControllerBase
    {
        private readonly PalmDeviceWrapper _palm;
        private readonly Service_start _service;
        public PalmController(Service_start service)
        {
            _palm = new PalmDeviceWrapper();
            _service = service;
        }

        [HttpGet("start-palm")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult StartCapture()
        {
            if (!_service._IsOpen_palm) {
                _palm.Initialize();
                _service._IsOpen_palm = true;
                return Ok("Start Capture");
            }
            else
            {
                return Ok("Already Start Capture");
            }
        }

        [HttpGet("finish-palm")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Finish_palm()
        {
            if (_service._IsOpen_palm)
            {
                _palm.Close();
                _service._IsOpen_palm = false;
                _palm.SetLedMode(3);
                return Ok("Stop Capture");
            }else{
                return Ok("Already Stop Capture");
            }
        }

        [HttpGet("palmbiometric/{userId}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult GetFaceBiometric(int userId)
        {
            var data = AppDbContext.GetBiometricPalm(userId);

            if (data == null || data.Count == 0)
                return NotFound("No data found");

            return Ok(data);
        }

        [HttpGet("signbiometric/{userId}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult GetBiometricSign(int userId)
        {
            var data = AppDbContext.GetBiometricSign(userId);

            if (data == null || data.Count == 0)
                return NotFound("No data found");

            return Ok(data);
        }

        [HttpDelete("del_sign/{userId}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Delsign(int userId)
        {
            AppDbContext.DeleteSignature(userId);
            return Ok(new { message = "Delete success" });
        }

        [HttpDelete("del_palm/{userId}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Delpalm(int userId)
        {
            AppDbContext.DeletePalmVein(userId);
            return Ok(new { message = "Delete success" });
        }

        [HttpPost("enroll_sign")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> Enrollsign([FromForm] IFormFile image, [FromForm] int userId){

            if (image == null || image.Length == 0)
                return BadRequest("Image is required");

            byte[] Bytes = await ConvertToBytes(image);

            AppDbContext.InsertSignature(userId,Bytes,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            return Ok(new { message = "Enrollment success" });
        }

        [HttpPost("enroll")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> Enroll(
            [FromForm] IFormFile image_ir,
            [FromForm] IFormFile image_rgb,
            [FromForm] int userId)
        {
            if (image_ir == null || image_ir.Length == 0)
                return BadRequest("Image Infra Red is required");

            if (image_rgb == null || image_rgb.Length == 0)
                return BadRequest("Image RGB is required");

            byte[] irBytes = await ConvertToBytes(image_ir);
            byte[] rgbBytes = await ConvertToBytes(image_rgb);

            try
            {
                var result = await _palm.Extracted_data();

                AppDbContext.InsertPalmVein(
                    userId,
                    irBytes,
                    rgbBytes,
                    result.rgb_data,
                    result.ir_data,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                );
            }
            catch (AccessViolationException ex)
            {
                return StatusCode(500, new
                {
                    error = "Native memory crash",
                    detail = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Extract failed",
                    detail = ex.Message
                });
            }

            return Ok(new { message = "Enrollment success" });
        }

        [HttpGet("previewrgb")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult PreviewRgb()
        {
            try
            {
                byte[] png = _palm.CaptureRgbPng();

                if (png == null || png.Length == 0)
                    return StatusCode(500, "Camera returned empty image");

                return File(png, "image/png");
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        [HttpGet("previewir")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult PreviewIr()
        {
            try
            {
                byte[] png = _palm.CaptureIrPng();

                if (png == null || png.Length == 0)
                    return StatusCode(500, "Camera returned empty image");

                return File(png, "image/png");
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        [HttpGet("palmvein/{userId}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult GetFinger(int userId)
        {
            var data = AppDbContext.GetPalmVeinByUserId(userId);

            if (data == null)
                return NotFound("PalmVein not found");

            return Ok(data);
        }

        [HttpGet("Palm_match")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> CompareUpload()
        {
            var palm_match = AppDbContext.GetPalm();

            if (palm_match == null || palm_match.Count == 0)
                return NotFound("No palm data in database");

            var result = await _palm.Extracted_data();

            if (result.ir_data == null || result.rgb_data == null ||
                result.ir_data.Length == 0 || result.rgb_data.Length == 0)
                return BadRequest("Palm features are empty");

            foreach (var record in palm_match)
            {
                if (record.Ir_data == null || record.Rgb_data == null)
                    continue;

                if (record.Ir_data.Length == 0 || record.Rgb_data.Length == 0)
                    continue;

                var (irScore, rgbScore) = _palm.Compare_Data(
                    result.rgb_data,
                    result.ir_data,
                    record.Rgb_data,
                    record.Ir_data
                );

                if (irScore > 0.75 && rgbScore > 0.75)
                {
                    return Ok(new
                    {
                        record.Id,
                        record.UserID,
                        record.Name,
                        record.Address,
                        record.Date,
                        v = irScore + "-" + rgbScore
                    });
                }
            }

            return NotFound("No match found");
        }
        private async Task<byte[]> ConvertToBytes(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return null;

            using (var ms = new MemoryStream())
            {
                await file.CopyToAsync(ms);
                return ms.ToArray();
            }
        }
    }

}
