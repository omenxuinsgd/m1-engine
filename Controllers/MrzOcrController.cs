using M_ONE_IO_service;
using Microsoft.AspNetCore.Mvc;
using OpenCvSharp;
using SixLabors.ImageSharp.PixelFormats;
using System.Drawing;
using ZXing;
using SixLabors.ImageSharp;
using System.Runtime.InteropServices;

namespace M_One_IO.Controllers
{
    [ApiController]
    [Route("api/ocr")]
    public class MrzOcrController : ControllerBase
    {
        private readonly MrzOcrReader _ocr;
        private static Rect paddedRect;

        public MrzOcrController(MrzOcrReader ocr)
        {
            _ocr = ocr;
        }

        [HttpPost("mrz_img")]
        public async Task<IActionResult> ReadMrz_img(IFormFile image)
        {
            if (image == null || image.Length == 0)
                return BadRequest("No image uploaded");

            byte[] bytes;
            using (var ms = new MemoryStream())
            {
                await image.CopyToAsync(ms);
                bytes = ms.ToArray();
            }

            Mat src = Cv2.ImDecode(bytes, ImreadModes.Color);
            if (src.Empty())
                return BadRequest("Invalid image");

            Mat mrzImage = OCRrecognition(src);
            if (mrzImage == null)
                return NotFound("MRZ not found");

            // Convert Mat → byte[]
            Cv2.ImEncode(".jpg", mrzImage, out byte[] outputBytes);
            // Convert image to Base64
            string base64Image = Convert.ToBase64String(outputBytes);

            Cv2.ImEncode(".jpg", new Mat(mrzImage, paddedRect), out byte[] outputBytes_);
            var result = _ocr.ReadMrz(outputBytes_);



            return Ok(new
            {
                image = base64Image,
                raw = result.RawMrz,
                parsed = result.Parsed
            });
        }


        [HttpPost("doc_img")]
        public async Task<IActionResult> Read_img(IFormFile image)
        {
            if (image == null || image.Length == 0)
                return BadRequest("No image uploaded");

            byte[] bytes;
            using (var ms = new MemoryStream())
            {
                await image.CopyToAsync(ms);
                bytes = ms.ToArray();
            }

            Mat src = Cv2.ImDecode(bytes, ImreadModes.Color);
            if (src.Empty())
                return BadRequest("Invalid image");

            src = CleanForOCR(src);
            // SAVE IMAGE
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "saved");
            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            string fileName = "doc_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".jpg";
            string fullPath = Path.Combine(folder, fileName);
            Cv2.ImWrite(fullPath, src);

            Cv2.ImEncode(".jpg", src, out byte[] outputBytes);
            string base64Image = Convert.ToBase64String(outputBytes);
            var result = _ocr.ReadDoc(outputBytes);

            return Ok(new
            {
                image = base64Image,
                raw = result
            });
        }
        static Mat OCRrecognition(Mat image)
        {
            int fixedWidth = 800;
            double scale = (double)fixedWidth / image.Width;
            int newHeight = (int)(image.Height * scale);

            Mat resized = new Mat();
            Cv2.Resize(image, resized, new OpenCvSharp.Size(fixedWidth, newHeight));

            var mrzRect = DetectMRZ(resized);

            if (mrzRect != null)
            {
                var rect = mrzRect.Value;

                int paddingX = (int)(rect.Width * 0.02);
                int paddingY = (int)(rect.Height * 0.3);

                int x = Math.Max(rect.X - paddingX, 0);
                int y = Math.Max(rect.Y - paddingY, 0);

                int width = Math.Min(rect.Width + paddingX * 2, resized.Width - x);
                int height = Math.Min(rect.Height + paddingY * 2, resized.Height - y);

                paddedRect = new Rect(x, y, width, height);
                Cv2.Rectangle(resized, paddedRect, Scalar.Red, 1);

                return resized;
            }

            return null;
        }

        static Rect? DetectMRZ(Mat src)
        {
            Mat gray = new Mat();
            Cv2.CvtColor(src, gray, ColorConversionCodes.BGR2GRAY);

            // Blackhat to highlight dark text on light background
            Mat rectKernel = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(25, 10));
            Mat blackhat = new Mat();
            Cv2.MorphologyEx(gray, blackhat, MorphTypes.BlackHat, rectKernel);

            // Sobel after blackhat
            Mat gradX = new Mat();
            Cv2.Sobel(blackhat, gradX, MatType.CV_32F, 1, 0);
            Cv2.ConvertScaleAbs(gradX, gradX);

            // Blur + threshold
            Cv2.GaussianBlur(gradX, gradX, new OpenCvSharp.Size(5, 5), 0);
            Mat binary = new Mat();
            Cv2.Threshold(gradX, binary, 120, 255, ThresholdTypes.Otsu | ThresholdTypes.Binary);

            // Strong horizontal close to merge MRZ1 + MRZ2
            Mat sqKernel = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(40, 25));
            Mat morph = new Mat();
            Cv2.MorphologyEx(binary, morph, MorphTypes.Close, sqKernel);

            // Find contours
            Cv2.FindContours(morph, out OpenCvSharp.Point[][] contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);

            int imageWidth = src.Width;
            int imageHeight = src.Height;

            Rect? bestRect = null;
            double maxArea = 0;

            foreach (var contour in contours)
            {
                var rect = Cv2.BoundingRect(contour);
                double aspectRatio = (double)rect.Width / rect.Height;
                double area = rect.Width * rect.Height;

                if (rect.Width > imageWidth * 0.5 &&
                    rect.Y > imageHeight * 0.4 &&
                    aspectRatio > 3)
                {
                    if (area > maxArea)
                    {
                        maxArea = area;
                        bestRect = rect;
                    }
                }
            }

            return bestRect;
        }

        [HttpPost("BarcodeQr_img")]
        public async Task<IActionResult> Read_barcode(IFormFile image)
        {
            if (image == null || image.Length == 0)
                return BadRequest("No image uploaded");

            byte[] bytes;
            using (var ms = new MemoryStream())
            {
                await image.CopyToAsync(ms);
                bytes = ms.ToArray();
            }

            Mat src = Cv2.ImDecode(bytes, ImreadModes.Color);

            if (src.Empty())
                return BadRequest("Invalid image");

            Result result = null;
            // STEP 1: try original
            src = CleanForOCR(src);
            result = Decode(src);
            if (result != null) return OkResult(result);

            // STEP 2: grayscale only
            Mat gray = new Mat();
            Cv2.CvtColor(src, gray, ColorConversionCodes.BGR2GRAY);
            gray = CleanForOCR(gray);
            result = Decode(gray);
            if (result != null) return OkResult(result);

            // STEP 3: light threshold (NOT aggressive)
            Mat thresh = new Mat();
            Cv2.AdaptiveThreshold(gray, thresh, 255,
                AdaptiveThresholdTypes.GaussianC,
                ThresholdTypes.Binary, 31, 12);

            thresh = CleanForOCR(thresh);
            result = Decode(thresh);
            if (result != null) return OkResult(result);

            // STEP 4: optional sharpen
            Mat sharp = new Mat();
            float[,] k = { { 0, -1, 0 }, { -1, 5, -1 }, { 0, -1, 0 } };
            Cv2.Filter2D(gray, sharp, -1, Mat.FromArray(k));

            result = Decode(sharp);
            if (result != null) return OkResult(result);

            // FINAL
            return Ok(new { success = false, message = "No barcode/QR found" });
        }
        private Result Decode(Mat mat)
        {
            Mat gray = new Mat();

            if (mat.Channels() == 3)
                Cv2.CvtColor(mat, gray, ColorConversionCodes.BGR2GRAY);
            else
                gray = mat.Clone();

            byte[] data = new byte[gray.Rows * gray.Cols];
            Marshal.Copy(gray.Data, data, 0, data.Length);

            var reader = new BarcodeReaderGeneric
            {
                AutoRotate = true,
                TryInverted = true,
                Options = new ZXing.Common.DecodingOptions
                {
                    TryHarder = true,
                    PureBarcode = false,
                    PossibleFormats = new[]
                    {
                BarcodeFormat.QR_CODE,
                BarcodeFormat.CODE_128,
                BarcodeFormat.EAN_13,
                BarcodeFormat.CODE_39,
                BarcodeFormat.UPC_A
            }
                }
            };

            var luminance = new RGBLuminanceSource(
                data,
                gray.Width,
                gray.Height,
                RGBLuminanceSource.BitmapFormat.Gray8
            );

            return reader.Decode(luminance);
        }

        private IActionResult OkResult(Result result)
        {
            return Ok(new
            {
                success = true,
                text = result.Text,
                format = result.BarcodeFormat.ToString()
            });
        }
        public Mat CleanForOCR(Mat src)
        {
            Mat gray = new Mat();
            Mat denoise = new Mat();
            Mat blur = new Mat();
            Mat bin = new Mat();
            Mat result = new Mat();

            // 1 grayscale
            Cv2.CvtColor(src, gray, ColorConversionCodes.BGR2GRAY);

            // 2 remove raster noise
            Cv2.FastNlMeansDenoising(gray, denoise, 15, 7, 21);

            // 3 slight blur
            Cv2.GaussianBlur(denoise, blur, new OpenCvSharp.Size(3, 3), 0);

            // 4 OTSU (better than adaptive for your image)
            Cv2.Threshold(
                blur,
                bin,
                50,
                255,
                ThresholdTypes.Binary | ThresholdTypes.Otsu
            );

            Mat kernel = Cv2.GetStructuringElement(
                MorphShapes.Rect,
                new OpenCvSharp.Size(3, 3));

            Cv2.MorphologyEx(
                bin,
                result,
                MorphTypes.Open,
                kernel
            );

            return result;
        }
    }
}
