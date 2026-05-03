using Device.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace M_One_IO.Controllers
{
    [ApiController]
    [Route("api/printer")]
    public class PrinterAPIController : ControllerBase
    {
        private readonly ThermalPrinterService58mm _printer;

        public PrinterAPIController(ThermalPrinterService58mm printer)
        {
            _printer = printer;
        }

        [HttpPost("print-text")]
        public IActionResult PrintText([FromBody] string text)
        {
            var result = _printer.ExecutePrint(printer =>
            {
                printer.Init();

                printer.SetAlign(0); // LEFT
                printer.SetFontNormal();
                printer.SetBold(false);
                //printer.Feed(1);
                printer.PrintText(text);
                // printer.sending_text();

              
                printer.Init();
                Thread.Sleep(200);

            });

            return Ok(result);
        }

        [HttpPost("print-qrcode")]
        public IActionResult PrintQRCode([FromBody] string qr)
        {
            var result = _printer.ExecutePrint(printer =>
            {
                printer.Init();

               
                //printer.Feed(1);

                printer.SetFontNormal();
                printer.SetBold(false);


                printer.SetAlign(1); // CENTER

                printer.PrintQRCode(qr, 6);

                printer.Feed(2);
                printer.Init();
                Thread.Sleep(200);


            });

            return Ok(result);
        }

        [HttpPost("print-barcode")]
        public IActionResult PrintBarcode([FromBody] string barcode)
        {
            var result = _printer.ExecutePrint(printer =>
            {
                printer.Init();

                printer.SetAlign(1); // CENTER

                printer.PrintBarcode(barcode);

                printer.Feed(2);
                printer.Init();
                Thread.Sleep(200);

            });

            return Ok(result);
        }

        [HttpPost("print-sample")]
        public IActionResult PrintSample()
        {
            string currentTime = DateTime.Now.ToString("dd MMM yyyy HH:mm");
            string queueNumber = GenerateQueueNumber();
            var result = _printer.ExecutePrint(printer =>
            {
                printer.Init();

                printer.SetAlign(0);

                printer.SetFontNormal();
                printer.SetBold(false);

                printer.PrintText("SELAMAT DATANG DI");
                printer.PrintText("Kantor Imigrasi Kelas I TPI MAKASSAR");
                printer.PrintText("Makassar");
                printer.PrintText(currentTime);
                printer.PrintText("Nomor Antrian:");
                printer.SetFontLarge();
                printer.SetBold(true);
                printer.PrintText(queueNumber);
                printer.Feed(1);
                printer.SetFontNormal();
                printer.SetBold(false);
                printer.PrintText("Jenis Pelayanan:");
                printer.PrintText("Layanan M-Paspor");
                //printer.PrintText("---------------------------");
                printer.PrintText("=============================");
                printer.PrintText("Kode Booking: ABC123");
                printer.Feed(2);

                printer.SetAlign(1); // CENTER

                printer.PrintQRCode("https://himalayakarya.com/", 8);

                printer.Feed(1);
                printer.Init();
                Thread.Sleep(200);

            });

            return Ok(result);
        }

        private static int _queueNumber = 15; // start A015

        private string GenerateQueueNumber()
        {
            _queueNumber++;
            return "A" + _queueNumber.ToString("D3");
        }
    }

}