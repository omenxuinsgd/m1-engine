using System;
using System.Diagnostics;
using Device.Core.Interfaces;
using Device.Core.SDK.Bioslim10;
using Device.Core.Services;
using M_One_IO;
using M_ONE_IO.Controllers;
using M_ONE_IO_service;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("https://localhost:7180", "http://localhost:5160");
Directory.SetCurrentDirectory(AppContext.BaseDirectory);
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite("Data Source=M_ONE_AIO.db"));
AppDbContext.InitializeDatabase();
// 1️⃣ Configure CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowLocalhost", policy =>
    {
        policy
            .AllowAnyOrigin()   // allows requests from any domain
            .AllowAnyMethod()   // allows GET, POST, PUT, DELETE, etc.
            .AllowAnyHeader();  // allows any headers
    });
});
builder.Services.AddSingleton<MrzOcrReader>(sp =>
{
    var basePath = AppContext.BaseDirectory;
    var tessPath = Path.Combine(basePath, "tessdata");
    return new MrzOcrReader(tessPath);
});

builder.Services.AddSingleton<PalmDeviceWrapper>();
builder.Services.AddSingleton<Sinosecu_passport_scanner>();
builder.Services.AddSingleton<NfcReader>();

///////////////////////////////////////////////////////
builder.Services.AddSingleton<IFingerprintWrapper, BioSlim10SDKWrapper>();
builder.Services.AddSingleton<IFingerPrintService, FingerprintService>();
builder.Services.AddSingleton<FingerprintService_Bridge>();
builder.Services.AddTransient<ThermalPrinterService58mm>(sp => new ThermalPrinterService58mm("COM8", 9600));
builder.Services.AddSingleton<Service_start>();
builder.Services.AddSingleton<BatteryHelper>();
////////
builder.Services.AddControllers();
builder.Services.AddRazorPages(); // if present
BMSbattery.Start();   // run once here
var app = builder.Build();
app.Use(async (context, next) =>
{
    context.Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate, max-age=0";
    context.Response.Headers["Pragma"] = "no-cache";
    context.Response.Headers["Expires"] = "0";

    await next();
});
// 3️⃣ Apply CORS middleware **before controllers**
app.Services.GetRequiredService<FingerprintService_Bridge>();
app.UseCors("AllowLocalhost");
app.UseStaticFiles();

// 4️⃣ Map controllers
app.MapControllers();

M_ONE_IO.Controllers.CameraBuffer.Init(); // Inisialisasi di sini
// 5️⃣ Run app
app.Run();