using Microsoft.AspNetCore.Mvc;
using M_ONE_IO_service;
using System.Reflection.PortableExecutable;

namespace M_One_IO.Controllers
{

    [ApiController]
    [Route("api/nfc")]
    public class NfcController : ControllerBase
    {
        private readonly NfcReader _nfc;
        private readonly Service_start _service;

        public NfcController(NfcReader nfc, Service_start service)
        {
            _nfc = nfc;
            _service = service;
        }

        /*[HttpGet("BACKey")]
        public IActionResult BAC()
        {
            _nfc._BACKeys("X0000508<","000909","270719");
            return Ok("NFC service BAC");
        }*/

        [HttpPost("BACKey")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public Task<IActionResult> BAC([FromForm] string nomor_document, [FromForm] string dob, [FromForm] string doe)
        {
            _nfc._BACKeys(nomor_document, dob, doe);
            return Task.FromResult<IActionResult>(Ok(new { message = "NFC Get BAC" }));
        }
        [HttpGet("start")]
        public IActionResult Start()
        {
            if (!_service._IsOpen_nfc)
            {
                _nfc.Start();
                _service._IsOpen_nfc = true;
                return Ok("NFC service started");
            }else{
                return Ok("NFC already service started");
            }
        }
        [HttpGet("stop")]
        public IActionResult Stop()
        {
            if (!_service._IsOpen_nfc)
            {
                _nfc.Stop();
                _service._IsOpen_nfc = false;
                return Ok("NFC service stop");
            }else{
                return Ok("NFC already service stop");
            }
        }

        [HttpGet("mrz")]
        public IActionResult GetMrz()
        {
            return Content(_nfc.LoadDG1data(), "application/json");
        }
        [HttpGet("image")]
        public IActionResult GetImage()
        {
            try
            {
                var img = _nfc.LoadDG2Image();

                if (img == null || img.Length == 0)
                    return NoContent(); // 204

                return File(img, "image/jpeg");
            }
            catch (Exception ex)
            {
                // optionally log ex here
                return NoContent(); // or StatusCode(500)
            }
        }

    }
}
