using M_ONE_IO_service;
using Microsoft.AspNetCore.Mvc;
using TesseractOCR.Renderers;

namespace M_One_IO.Controllers
{
    [ApiController]
    [Route("api/scanner")]
    public class Sinosecu_scanner : ControllerBase
    {
        private readonly Sinosecu_passport_scanner _scanner;

        public Sinosecu_scanner(Sinosecu_passport_scanner scanner)
        {
            _scanner = scanner;
        }

        [HttpGet("scanner_finish")]
        public IActionResult Stop()
        {
            _scanner.Finish_sinosecu();
            return Ok("scanner_finish success");
        }
        [HttpGet("scanner_start")]
        public IActionResult Start()
        {
            _scanner.Initialize_sinosecu();
            return Ok("Sanner service started");
        }

        [HttpGet("scanner_mrz")]
        public IActionResult GetMrz()
        {
            return Ok(new { parsed = _scanner.Sinosecu_MRZ() });
        }
        [HttpGet("scanner_mrzdg")]
        public IActionResult GetMrzDG()
        {
            return Ok(new { parsed = _scanner.Sinosecu_DG() });
        }
        [HttpGet("scanner_profil")]
        public IActionResult Get_photo_profil()
        {
            var img = _scanner.Sinosecu_Img(1);

            if (img == null || img.Length == 0)
                return NotFound("Image not available");

            return File(img, "image/jpeg");
        }
        [HttpGet("scanner_ir_img")]
        public IActionResult Get_ir_img()
        {
            var img = _scanner.Sinosecu_Img(2);

            if (img == null || img.Length == 0)
                return NotFound("Image not available");

            return File(img, "image/jpeg");
        }
        [HttpGet("scanner_o_img")]
        public IActionResult Get_o_img()
        {
            var img = _scanner.Sinosecu_Img(3);

            if (img == null || img.Length == 0)
                return NotFound("Image not available");

            return File(img, "image/jpeg");
        }

        [HttpGet("scanner_uv_img")]
        public IActionResult Get_uv_img()
        {
            var img = _scanner.Sinosecu_Img(4);

            if (img == null || img.Length == 0)
                return NotFound("Image not available");

            return File(img, "image/jpeg");
        }

        [HttpGet("scanner_rgb_img")]
        public IActionResult Get_rgb_img()
        {
            var img = _scanner.Sinosecu_Img(5);

            if (img == null || img.Length == 0)
                return NotFound("Image not available");

            return File(img, "image/jpeg");
        }

    }
}
