using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using HidSharp;
using M_One_IO;
using M_One_IO.Model;
using M_ONE_IO_service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace M_ONE_IO.Controllers
{
    [ApiController]
    [Route("help")]
    public class HelpController : ControllerBase
    {
        private readonly EndpointDataSource _endpointSource;

        public HelpController(EndpointDataSource endpointSource)
        {
            _endpointSource = endpointSource;
        }

        [HttpGet]
        public IActionResult Index()
        {
            var endpoints = _endpointSource.Endpoints
                .OfType<RouteEndpoint>()
                .Select(e => new
                {
                    Route = e.RoutePattern.RawText,
                    Method = e.Metadata
                        .OfType<HttpMethodMetadata>()
                        .FirstOrDefault()?.HttpMethods.FirstOrDefault()
                })
                .OrderBy(e => e.Route);

            var html = "<h1>API Help Page</h1>";
            html += "<table border='1' cellpadding='5'>";
            html += "<tr><th>Method</th><th>Route</th></tr>";

            foreach (var e in endpoints)
            {
                html += $"<tr><td>{e.Method}</td><td>{e.Route}</td></tr>";
            }

            html += "</table>";

            return Content(html, "text/html");
        }
    }
    [ApiController]
    [Route("api/face")]
    public class FaceController : ControllerBase
    {
        public FaceController()
        {
            try { CameraBuffer.Init(); } catch { }
        }


        [HttpGet("capture")]
        public IActionResult Capture()
        {
            try
            {
                var image = CameraBuffer.GetFrame();
                if (image == null)
                    return StatusCode(500, "No frame yet");

                return File(image, "image/jpeg");
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.ToString());
            }
        }

        [HttpGet("snapshot")]
        public async Task<IActionResult> Snapshot()
        {
            try
            {
                var image = CameraBuffer.GetFrame();
                if (image == null)
                    return StatusCode(500, "No frame yet");

                return File(image, "image/jpeg");
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.ToString());
            }
        }

        [HttpPost("tracking")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> TrackFace([FromForm] IFormFile frame)
        {
            if (frame == null || frame.Length == 0)
                return BadRequest("Frame is required");

            byte[] frameBytes;
            using (var ms = new MemoryStream())
            {
                await frame.CopyToAsync(ms);
                frameBytes = ms.ToArray();
            }

            using var faceImg = livestreaming.TrackingFace(frameBytes);

            if (faceImg == null)
                return NotFound("No face detected");

            byte[] imageBytes = livestreaming.ImageToBytes(faceImg);
            return File(imageBytes, "image/jpeg");
        }

        [HttpPost("attributes")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> GetFaceAttributes([FromForm] IFormFile frame)
        {
            if (frame == null || frame.Length == 0)
                return BadRequest("Frame is required");

            byte[] frameBytes;
            using (var ms = new MemoryStream())
            {
                await frame.CopyToAsync(ms);
                frameBytes = ms.ToArray();
            }

            string result = livestreaming.ProcessFrame(frameBytes);
            return Content(result, "application/json");
        }

        [HttpGet("dashboard_counts")]
        public IActionResult GetCounts()
        {
            var result = AppDbContext.GetDashboardCounts();
            return Ok(result);
        }

        [HttpGet("regbiometric/{userId}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult getRegistrationByUserId(int userId)
        {
            var data = AppDbContext.GetRegistrationByUserId(userId);

            if (data == null || data.Count == 0)
                return NotFound("No data found");

            return Ok(data);
        }
        [HttpDelete("del_reg/{userId}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult DelReg(int userId)
        {
            AppDbContext.DeleteByUserId(userId);
            return Ok(new { message = "Delete success" });
        }

        [HttpGet("faces/{userId}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult GetFace(int userId)
        {
            var data = AppDbContext.GetFaceByUserId(userId);

            if (data == null || data.Count == 0)
                return NotFound("No data found");

            return Ok(data);
        }

        [HttpDelete("del_face/{userId}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Delface(int userId)
        {
            AppDbContext.DeleteFaceRecognition(userId);
            return Ok(new { message = "Delete success" });
        }

        [HttpGet("reg/{userId}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult GetRegistration(int userId)
        {
            var data = AppDbContext.GetRegistrationByUserId(userId);

            if (data == null || data.Count == 0)
                return NotFound("No data found");

            return Ok(data);
        }

        [HttpGet("facebiometric/{userId}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult GetFaceBiometric(int userId)
        {
            var data = AppDbContext.GetBiometricFace(userId);

            if (data == null || data.Count == 0)
                return NotFound("No data found");

            return Ok(data);
        }

        [HttpPost("registration")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> RagistrationData([FromForm] int userId, [FromForm] string Name, [FromForm] string Address)
        {
            if (userId == 0 || Name == null || Address == null)
                return BadRequest("Form is required");

            var status = AppDbContext.InsertRegistration_check(userId, Name, Address, userId.ToString(), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            if (status) { 
                return Ok(new { message = "Registration success" });
            }else{
                return BadRequest(new
                {
                    success = false,
                    message = "Registration Fail..."
                });
            }
        }

        [HttpPost("enroll")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> Enroll([FromForm] IFormFile frame,[FromForm] int userId)
        {
            if (frame == null || frame.Length == 0)
                return BadRequest("Frame is required");

            byte[] frameBytes;
            using (var ms = new MemoryStream())
            {
                await frame.CopyToAsync(ms);
                frameBytes = ms.ToArray();
            }

            float[] features = livestreaming.Enrollment(frameBytes);

            if (features == null)
                return NotFound("No face detected");

            AppDbContext.InsertFaceRecognition(userId, frameBytes, features, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            return Ok(new { message = "Enrollment success" });
        }

        // POST api/face/match
        [HttpPost("Face_match")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> Matchs([FromForm] IFormFile frame1)
        {
            if (frame1 == null)
                return BadRequest("Both frames are required");

            byte[] bytes1;

            using (var ms = new MemoryStream())
            {
                await frame1.CopyToAsync(ms);
                bytes1 = ms.ToArray();
            }

            // Extract features
            float[] feature1 = livestreaming.Enrollment(bytes1);
            List<FaceRecord> face_match =  AppDbContext.GetFace();

            if (feature1 == null)
                return NotFound("No face detected in one of the images");

            var json = new JsonObject {};

            for (int i = 0; i < face_match.Count; i++)
            {
                if (livestreaming.matching(feature1, face_match[i].Feature))
                {
                    json = new JsonObject
                    {
                        ["Id"] = face_match[i].Id,
                        ["UserID"] = face_match[i].UserID,
                        ["Name"] = face_match[i].Name,
                        ["Address"] = face_match[i].Address,
                        ["Date"] = face_match[i].Date
                    };

                    break;
                }
            }
            return Ok(json);
        }

        [HttpGet("data_personal")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public  IActionResult data_personal()
        {
            List<Registration> data_personal = AppDbContext.GetRegistration();

            var jsonArray = new JsonArray();

            for (int i = 0; i < data_personal.Count; i++)
            {
                var item = new JsonObject
                {
                    ["Id"] = data_personal[i].Id,
                    ["UserID"] = data_personal[i].UserID,
                    ["Name"] = data_personal[i].Name,
                    ["Address"] = data_personal[i].Address,
                    ["Date"] = data_personal[i].Date
                };

                jsonArray.Add(item);
            }

            return Ok(jsonArray);
        }

        [HttpDelete("del_allpersonal")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult del_allpersonal()
        {
            AppDbContext.ClearAllData();
            return Ok(new { message = "Delete All success" });
        }

        [HttpDelete("del_allpersonal_byuser/{userId}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult DeleteAllByUserId(int userId)
        {
            AppDbContext.DeleteAllByUserId(userId);
            return Ok(new { message = "Delete success" });
        }

        [HttpGet("battery")]
        public IActionResult Battery()
        {
            var status = BMSbattery.Getbattery();
            return Ok(status);
        }
    }
    //////////////////////////////////////////////////////////////////////////////////////////////
    public static class BMSbattery
    {
        static HidStream stream;
        const byte OLED_ADDR = 0x3C;

        private static bool running = true;

        private static void BatteryLoop()
        {
            while (running)
            {
                UpdateBattery();
                Thread.Sleep(500);
            }
        }
        public static void Start()
        {
            var device = DeviceList.Local
                .GetHidDevices(0x10C4, 0xEA90)
                .FirstOrDefault();

            if (device == null) return;
            if (!device.TryOpen(out stream)) return;

            InitCP2112();
            OledInit();
            OledClear();
            DrawBitmapArduino(0, 0, 128, 64, Logo_Majore);
            Thread.Sleep(5000);
            Thread batteryThread = new Thread(BatteryLoop);
            batteryThread.IsBackground = true;
            batteryThread.Start();
        }
        public static BatteryInfo Getbattery() {
            var battery = BatteryHelper.GetBattery();
            return battery;
        }
        private static void UpdateBattery()
        {
            ClearBatteryArea();
            ClearRect(95, 15, 36, 36);
            var battery = BatteryHelper.GetBattery();

            if (battery == null)
            {
                DrawBattery(0);
                DrawBitmap(95, 15, 36, 36, empty_battery_charger);
            }
            else if (battery.Percent == -1)
            {
                DrawBattery(0);
                DrawBitmap(95, 15, 36, 36, empty_battery_charger);
            }
            else
            {
                int batterys = (battery.Percent + 19) / 20;
                DrawBattery(batterys);
            }
            if (battery.PluggedIn)
            {
                DrawBitmap(95, 15, 36, 36, battery_charger);
            }
        }

        static void InitCP2112()
        {
            byte[] report = new byte[17];

            report[0] = 0x06; // SMBus Config
            report[1] = 0x00;
            report[2] = 0x01;
            report[3] = 0x86;
            report[4] = 0xA0; //100kHz

            stream.SetFeature(report);
        }

        static void WriteI2C(byte[] data)
        {
            if (data.Length > 61)
                throw new Exception("CP2112 max write payload is 61 bytes");

            byte[] packet = new byte[64];   // fixed HID report size

            packet[0] = 0x14;              // Write Request
            packet[1] = (byte)(OLED_ADDR << 1);
            packet[2] = (byte)data.Length;

            Array.Copy(data, 0, packet, 3, data.Length);

            stream.Write(packet);
        }
        static void Data(params byte[] d)
        {
            int pos = 0;

            while (pos < d.Length)
            {
                int len = Math.Min(16, d.Length - pos); // safe chunk

                byte[] chunk = new byte[len + 1];
                chunk[0] = 0x40; // OLED data mode

                Array.Copy(d, pos, chunk, 1, len);

                WriteI2C(chunk);

                pos += len;
            }
        }
        static void Cmd(params byte[] cmd)
        {
            byte[] data = new byte[cmd.Length + 1];
            data[0] = 0x00;
            Array.Copy(cmd, 0, data, 1, cmd.Length);
            WriteI2C(data);
        }

        static void OledInit()
        {
            Cmd(
                0xAE,
                0x20, 0x00,
                0xB0,

                0xC8,

                0x00,
                0x10,
                0x40,
                0x81, 0x7F,

                0xA1,

                0xA6,
                0xA8, 0x3F,
                0xD3, 0x00,
                0xD5, 0x80,
                0xD9, 0xF1,
                0xDA, 0x12,
                0xDB, 0x40,
                0x8D, 0x14,
                0xAF
            );
        }

        static void OledClear()
        {
            for (int page = 0; page < 8; page++)
            {
                Cmd((byte)(0xB0 + page), 0x00, 0x10);

                for (int i = 0; i < 128; i++)
                    Data(0x00);
            }
        }
        static void SetCursor(int x, int page)
        {
            Cmd((byte)(0xB0 + page));
            Cmd((byte)(0x00 + (x & 0x0F)));
            Cmd((byte)(0x10 + (x >> 4)));
        }
        static void ClearBatteryArea()
        {
            FillRect(0, 0, 95, 64, false);
        }
        static void DrawPixel(int x, int y, bool color = true)
        {
            if (x < 0 || x >= 128 || y < 0 || y >= 64) return;
            screen[x, y] = (byte)(color ? 1 : 0);
        }

        static void DrawRect(int x, int y, int w, int h)
        {
            for (int i = x; i < x + w; i++)
            {
                DrawPixel(i, y);
                DrawPixel(i, y + h - 1);
            }

            for (int j = y; j < y + h; j++)
            {
                DrawPixel(x, j);
                DrawPixel(x + w - 1, j);
            }
        }
        static void FillRect(int x, int y, int w, int h, bool color = true)
        {
            for (int yy = y; yy < y + h; yy++)
                for (int xx = x; xx < x + w; xx++)
                    DrawPixel(xx, yy, color);
        }

        static void DrawBattery(int lvl)
        {
            int x = 5;
            int y = 5;
            int w = 80;
            int h = 50;
            DrawRect(x, y - 2, w, h + 3);
            FillRect(x + w, y + 4, 4, h - 8, true);

            int padding = 3;
            int bricks = 5;

            int brickWidth = (w - (padding * (bricks + 1))) / bricks;

            for (int i = 0; i < lvl; i++)
            {
                int bx = x + padding + i * (brickWidth + padding);
                int by = y + padding;

                FillRect(bx, by, brickWidth, h - 2 * padding, true);
            }

            DisplayBuffer();
        }
        static byte[,] screen = new byte[128, 64];
        static void DisplayBuffer()
        {
            for (int page = 0; page < 8; page++)
            {
                SetCursor(0, page);

                for (int x = 0; x < 128; x++)
                {
                    byte data = 0;

                    for (int bit = 0; bit < 8; bit++)
                    {
                        if (screen[x, page * 8 + bit] == 1)
                            data |= (byte)(1 << bit);
                    }

                    Data(data);
                }
            }
        }
        static void DrawBitmapArduino(int x, int y, int w, int h, byte[] bmp)
        {
            int byteWidth = (w + 7) / 8;

            for (int yy = 0; yy < h; yy++)
            {
                for (int xx = 0; xx < w; xx++)
                {
                    if ((bmp[yy * byteWidth + xx / 8] & (128 >> (xx & 7))) != 0)
                    {
                        DrawPixel(x + xx, y + yy, true);
                    }
                }
            }

            DisplayBuffer();
        }
        static void DrawBitmap(int x, int y, int w, int h, byte[] bmp)
        {
            int byteWidth = (w + 7) / 8;

            for (int yy = 0; yy < h; yy++)
            {
                for (int xx = 0; xx < w; xx++)
                {
                    int index = yy * byteWidth + xx / 8;

                    if (index >= bmp.Length) return;

                    if ((bmp[index] & (0x80 >> (xx & 7))) != 0)
                        DrawPixel(x + xx, y + yy, true);
                }
            }
            DisplayBuffer();
        }
        static void ClearRect(int x, int y, int w, int h)
        {
            for (int yy = 0; yy < h; yy++)
            {
                for (int xx = 0; xx < w; xx++)
                {
                    DrawPixel(x + xx, y + yy, false);
                }
            }
        }
        static byte[] Logo_Majore = new byte[]{
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x03, 0xe0, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x1f, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xdf, 0xfb, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x03, 0xdf, 0xfb, 0xc0, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x0f, 0xdf, 0xfb, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x1f, 0xdf, 0xfb, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x3f, 0xdf, 0xfb, 0xfc, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x7f, 0xdf, 0xfb, 0xff, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xff, 0xdf, 0xfb, 0xff, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x01, 0xff, 0xdf, 0xfb, 0xff, 0x80, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x03, 0xff, 0xdf, 0xfb, 0xff, 0xc0, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x03, 0xff, 0xdf, 0xfb, 0xff, 0xc0, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x07, 0xff, 0xdf, 0xfb, 0xff, 0xe0, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x07, 0xff, 0x1f, 0xf8, 0xff, 0xe0, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x0f, 0xfe, 0x1f, 0xf8, 0x7f, 0xf0, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x0f, 0xfc, 0x1f, 0xf8, 0x7f, 0xf0, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x1f, 0xfc, 0x1f, 0xf8, 0x3f, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x1f, 0xf8, 0x1f, 0xf8, 0x3f, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x1f, 0xf8, 0x1f, 0xf8, 0x1f, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x1f, 0xf8, 0x1f, 0xf8, 0x1f, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x1f, 0xf0, 0x1f, 0xf8, 0x1f, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x1f, 0xf0, 0x1f, 0xf8, 0x1f, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x1f, 0xf0, 0x1f, 0xf8, 0x1f, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x1f, 0xf0, 0x1f, 0xf8, 0x1f, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x1f, 0xf8, 0x1f, 0xf8, 0x1f, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x1f, 0xf8, 0x1f, 0xf0, 0x1f, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x1f, 0xf8, 0x01, 0xc0, 0x1f, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x1f, 0xfc, 0x00, 0x00, 0x3f, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x1f, 0xfc, 0x00, 0x00, 0x3f, 0xf0, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x0f, 0xfe, 0x00, 0x00, 0x7f, 0xf0, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x0f, 0xff, 0x00, 0x00, 0xff, 0xf0, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x07, 0xff, 0x80, 0x01, 0xff, 0xe0, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x07, 0xff, 0xc0, 0x03, 0xff, 0xe0, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x03, 0xff, 0xc0, 0x03, 0xff, 0xe0, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x03, 0xff, 0xc0, 0x03, 0xff, 0xc0, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x01, 0xff, 0xc0, 0x03, 0xff, 0x80, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xff, 0xc0, 0x03, 0xff, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x7f, 0xc0, 0x03, 0xfe, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x3f, 0xc0, 0x03, 0xfc, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x1f, 0xc0, 0x03, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x07, 0xc0, 0x02, 0xe0, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x03, 0xc0, 0x03, 0x80, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x40, 0x02, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x0e, 0x06, 0x3e, 0x7e, 0x7e, 0x1f, 0xcf, 0xe0, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x0f, 0x0e, 0x3c, 0x7e, 0x7f, 0x9f, 0xef, 0xe0, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x0d, 0x1a, 0x3e, 0x7e, 0x7e, 0xdf, 0xef, 0xe0, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x0f, 0x9e, 0x3e, 0x4e, 0xf3, 0xdc, 0xae, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x0f, 0xfe, 0x77, 0x0e, 0xa1, 0xdc, 0xaf, 0xe0, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x0f, 0xfe, 0x41, 0x0e, 0xa1, 0xdf, 0xef, 0xe0, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x0e, 0xf6, 0xff, 0x0e, 0xa1, 0x5f, 0xcf, 0xe0, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x0e, 0xf6, 0xff, 0x7e, 0xf3, 0xdf, 0xce, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x0e, 0x66, 0xe6, 0xda, 0x7f, 0x95, 0xef, 0xe0, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x0e, 0x06, 0xc3, 0xfe, 0x3f, 0x1c, 0xef, 0xe0, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00
    };
        static byte[] battery_charger = new byte[]{
    0x00, 0x00, 0x10, 0x00, 0x00, 0x00, 0x00, 0x38, 0x00, 0x00, 0x00, 0x02, 0x30, 0x00, 0x00, 0x00,
    0x1e, 0x73, 0x80, 0x00, 0x00, 0x3e, 0x73, 0xc0, 0x00, 0x00, 0xfc, 0xf3, 0xf0, 0x00, 0x01, 0xfc,
    0xf3, 0xf8, 0x00, 0x03, 0xf1, 0xf0, 0xfc, 0x00, 0x07, 0xe1, 0xf0, 0x7e, 0x00, 0x07, 0x83, 0xf0,
    0x1e, 0x00, 0x0f, 0x83, 0xe0, 0x1f, 0x00, 0x1f, 0x07, 0xe0, 0x0f, 0x80, 0x1e, 0x07, 0xe0, 0x07,
    0x80, 0x1e, 0x0f, 0xe0, 0x07, 0x80, 0x3c, 0x0f, 0xe0, 0x03, 0xc0, 0x3c, 0x1f, 0xff, 0xe3, 0xc0,
    0x3c, 0x1f, 0xff, 0xe3, 0xc0, 0x3c, 0x3f, 0xff, 0xc3, 0xc0, 0x3c, 0x3f, 0xff, 0xc3, 0xc0, 0x3c,
    0x7f, 0xff, 0x83, 0xc0, 0x3c, 0x7f, 0xff, 0x83, 0xc0, 0x3c, 0x7f, 0xff, 0x03, 0xc0, 0x1e, 0x00,
    0x7f, 0x07, 0x80, 0x1e, 0x00, 0x7e, 0x07, 0x80, 0x1f, 0x00, 0x7e, 0x0f, 0x80, 0x0f, 0x80, 0x7c,
    0x1f, 0x00, 0x07, 0x80, 0xfc, 0x1e, 0x00, 0x07, 0xe0, 0xf8, 0x7e, 0x00, 0x03, 0xf0, 0xf8, 0xfc,
    0x00, 0x01, 0xfc, 0xf1, 0xf8, 0x00, 0x00, 0xfc, 0xf3, 0xf0, 0x00, 0x00, 0x3c, 0xe7, 0xc0, 0x00,
    0x00, 0x1c, 0xe7, 0x80, 0x00, 0x00, 0x00, 0xc4, 0x00, 0x00, 0x00, 0x01, 0xc0, 0x00, 0x00, 0x00,
    0x00, 0x80, 0x00, 0x00
    };
        static byte[] empty_battery_charger = new byte[]{
    0x00, 0x70, 0x00, 0xe0, 0x00, 0x00, 0xf8, 0x01, 0xf0, 0x00, 0x00, 0xfc, 0x01, 0xf0, 0x00, 0x00,
    0xfc, 0x03, 0xf0, 0x00, 0x00, 0xfc, 0x03, 0xf0, 0x00, 0x00, 0xfc, 0x03, 0xf0, 0x00, 0x00, 0xfc,
    0x03, 0xf0, 0x00, 0x00, 0xfc, 0x03, 0xf0, 0x00, 0x00, 0xfc, 0x03, 0xf0, 0x00, 0x00, 0xfc, 0x03,
    0xf0, 0x00, 0x00, 0xfc, 0x03, 0xf0, 0x00, 0x00, 0xfc, 0x03, 0xf0, 0x00, 0x00, 0xfc, 0x03, 0xf0,
    0x00, 0x00, 0xfc, 0x01, 0xf0, 0x00, 0x3f, 0xff, 0xff, 0xff, 0xc0, 0xff, 0xff, 0xff, 0xff, 0xf0,
    0xff, 0xff, 0xff, 0xff, 0xf0, 0xff, 0xff, 0xff, 0xff, 0xf0, 0xff, 0xff, 0xff, 0xff, 0xf0, 0xff,
    0xff, 0xdf, 0xff, 0xf0, 0x1f, 0xff, 0xdf, 0xff, 0x80, 0x1f, 0xff, 0x9f, 0xff, 0x80, 0x1f, 0xff,
    0x9f, 0xff, 0x80, 0x1f, 0xff, 0x0f, 0xff, 0x80, 0x1f, 0xff, 0x07, 0xff, 0x80, 0x1f, 0xfe, 0x07,
    0xff, 0x80, 0x1f, 0xfe, 0x0f, 0xff, 0x80, 0x0f, 0xff, 0x9f, 0xff, 0x80, 0x0f, 0xff, 0x9f, 0xff,
    0x00, 0x0f, 0xff, 0xbf, 0xff, 0x00, 0x0f, 0xff, 0x3f, 0xff, 0x00, 0x07, 0xff, 0xff, 0xfe, 0x00,
    0x03, 0xff, 0xff, 0xfc, 0x00, 0x03, 0xff, 0xff, 0xfc, 0x00, 0x00, 0xff, 0xff, 0xf0, 0x00, 0x00,
    0x7f, 0xff, 0xe0, 0x00, 0x00, 0x0f, 0xff, 0x00, 0x00, 0x00, 0x01, 0xf8, 0x00, 0x00, 0x00, 0x01,
    0xf8, 0x00, 0x00, 0x00, 0x01, 0xf8, 0x00, 0x00, 0x00, 0x01, 0xf8, 0x00, 0x00, 0x00, 0x01, 0xf8,
    0x00, 0x00, 0x00, 0x01, 0xf8, 0x00, 0x00, 0x00, 0x01, 0xf8, 0x00, 0x00, 0x00, 0x01, 0xf8, 0x00,
    0x00
    };

    }
        /// <summary>
        /// /////////////////////////////////////////////////////////////////////////////////////////
        /// </summary>
        public static class CameraBuffer
    {
        [DllImport("Oakd/oak-d-engine.dll", CallingConvention = CallingConvention.Cdecl)]
        static extern int InitCamera();

        [DllImport("Oakd/oak-d-engine.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern int CaptureImage(byte[] buffer, int bufferSize);

        public static byte[] LatestFrame;
        private static object _lock = new object();
        static bool initialized = false;

        //public static void Init()
        //{
        //    if (!initialized)
        //    {
        //        livestreaming.InitSeeta();
        //        InitCamera();
        //        StartCapture();   // ← must call this
        //        initialized = true;
        //    }
        //}

        private static readonly object _initLock = new object();

        public static void Init()
        {
            if (!initialized)
            {
                lock (_initLock)
                {
                    if (!initialized) // Double-check locking
                    {
                        livestreaming.InitSeeta();
                        InitCamera();
                        StartCapture();
                        initialized = true;
                    }
                }
            }
        }

        public static void StartCapture()
        {
            Task.Run(() =>
            {
                byte[] buffer = new byte[5 * 1024 * 1024]; // increase buffer
                while (true)
                {
                    int size = CaptureImage(buffer, buffer.Length);
                    if (size > 0)
                    {
                        lock (_lock)
                        {
                            LatestFrame = buffer.Take(size).ToArray();
                        }
                    }
                    Thread.Sleep(20); // ~30 FPS
                }
            });
        }

        public static byte[] GetFrame()
        {
            lock (_lock)
            {
                return LatestFrame;
            }
        }
    }
}
