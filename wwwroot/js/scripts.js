

window.addEventListener('DOMContentLoaded', event => {

    const sidebarToggle = document.body.querySelector('#sidebarToggle');
    if (sidebarToggle) {
        sidebarToggle.addEventListener('click', event => {
            event.preventDefault();
            document.body.classList.toggle('sb-sidenav-toggled');
            localStorage.setItem('sb|sidebar-toggle', document.body.classList.contains('sb-sidenav-toggled'));
        });
    }
});

const data = JSON.parse(localStorage.getItem("registrationData"));
if (data) {
    //console.log(data.userId);
    //console.log(data.fullName);
    //console.log(data.address);
}

/////////////////////////////////////////////////////////////////////////////////////face recognition/////////////////////////////////////////////////////

const baseUrl = "http://localhost:5160";

window.Getdashboardcounter = async function () {
    try {
        const res = await fetch(`${baseUrl}/api/face/dashboard_counts`);

        if (!res.ok) {
            console.log("API error:", res.status);
            return;
        }

        const data = await res.json();
        //console.log("Dashboard data:", data);
        document.getElementById("faceRecognition_").innerText = data.face ?? 0;
        document.getElementById("fingerPrint_").innerText = data.fingerPrint ?? 0;
        document.getElementById("palmVein_").innerText = data.palmVein ?? 0;
        document.getElementById("signature_").innerText = data.signature ?? 0;

    }catch (err) {
        console.error("Error loading dashboard:", err);
    }
};


window.initForm = async function (pages) {

    stopCamera();
    GetBattery();

    if (pages == 0) { loadRegistration(data.userId); Getdashboardcounter();}
    if (pages == 1) { loadFace(data.userId); openCamera(); } //initCameraSelect();
    if (pages == 2) { loadPalmVein(data.userId); }
    if (pages == 3) { initSignature(); loadSignature(data.userId); }
    if (pages == 4) { openCamera(); }
    if (pages == 5) { openCamera(); }
    if (pages == 6) { }
    if (pages == 7) { onStart_match(); }
    if (pages == 8) { loadFinger(data.userId); initFinger(); }
    if (pages == 9) { }

}

let isCameraRunning = false;
window.openCamera = async function () {
    try {
        if (isCameraRunning) return;

        isCameraRunning = true;

        async function loop() {
            if (!isCameraRunning) return;

            await processInBackground(
                `${baseUrl}/api/face/capture`,
                "camera"
            );

            // 🔥 control speed (instead of setInterval)
            setTimeout(loop, 100);
        }

        loop();

    } catch (err) {
        console.error("Camera error:", err);
        alert("Camera access denied or not available");
    }
};
window.stopCamera = function () {
    isCameraRunning = false;
};
window.takePhoto = async function () {

    const ts = new Date().getTime();

    // 1️⃣ Get snapshot from backend
    const snapshotRes = await fetch(`${baseUrl}/api/face/snapshot?ts=${ts}`);
    if (!snapshotRes.ok) {
        console.log("Snapshot failed");
        return;
    }

    const blob = await snapshotRes.blob();

    // 2️⃣ Send snapshot to tracking endpoint
    const formData = new FormData();
    formData.append("frame", blob, `frame_${ts}.jpg`);

    const trackingRes = await fetch(`${baseUrl}/api/face/tracking`, {
        method: "POST",
        body: formData
    });

    if (!trackingRes.ok) {
        console.log("Tracking failed");
        return;
    }

    // 3️⃣ Show processed image
    const processedBlob = await trackingRes.blob();
    const imgUrl = URL.createObjectURL(processedBlob);
    const canvas = document.getElementById("canvas");
    const ctx = canvas.getContext("2d");

    const img = new Image();
    img.onload = function () {
        canvas.width = img.width;
        canvas.height = img.height;
        ctx.drawImage(img, 0, 0);
        URL.revokeObjectURL(imgUrl);
    };

    img.src = imgUrl;

    const res = await fetch(`${baseUrl}/api/face/attributes`, {
        method: "POST",
        body: formData
    });

    if (res.ok) {
        const json = await res.json();
        document.getElementById("resultJson").textContent = JSON.stringify(json, null, 2);
    }
};

window.takeInfo = async function () {
    const video = document.getElementById("camera");
    const canvas = document.getElementById("canvas");

    canvas.width = video.videoWidth;
    canvas.height = video.videoHeight;

    const ctx = canvas.getContext("2d");
    ctx.drawImage(video, 0, 0);

    canvas.toBlob(async blob => {
        const formData = new FormData();
        formData.append("frame", blob, "capture.png");

        const res = await fetch(`${baseUrl}/api/face/attributes`, {
            method: "POST",
            body: formData
        });

        if (res.ok) {
            const json = await res.json();
            document.getElementById("resultJson").textContent = JSON.stringify(json, null, 2);
        }

    }, "image/png");
};
window.EnrollPhoto = async function () {

    const ts = new Date().getTime();
    const snapshotRes = await fetch(`${baseUrl}/api/face/snapshot?ts=${ts}`);
    if (!snapshotRes.ok) {
        console.log("Snapshot failed");
        return;
    }

    const blob = await snapshotRes.blob();
    const formData = new FormData();
    formData.append("frame", blob, `frame_${ts}.jpg`);
    formData.append("userId", data.userId);

    const res = await fetch(`${baseUrl}/api/face/enroll`, {
        method: "POST",
        body: formData
    });

    if (res.ok) {
        const json = await res.json();
        document.getElementById("resultJson").textContent = JSON.stringify(json, null, 2);
        loadFace(data.userId);
    }
};
window.delFace = async function () {

    if (!confirm("Are you sure to delete?")) return;

    const res = await fetch(`${baseUrl}/api/face/del_face/${data.userId}`, {
        method: "DELETE"
    });

    if (res.ok) {
        loadFace(data.userId);
    } else {
        alert("Delete failed");
    }
}
window.loadFace = async function (userId) {

    try {
        const response = await fetch(`${baseUrl}/api/face/facebiometric/${userId}`);

        if (!response.ok) {
            return;
        }

        const data = await response.json();
        const tableBody = document.getElementById("tableBody_face");
        tableBody.innerHTML = ""; // clear old data

        data.forEach(item => {

            const imageBase64 = `data:image/jpeg;base64,${item.Image}`;
            const row = `
                <tr>
                    <td>${item.UserID}</td>
                    <td>${item.Name}</td>
                    <td>${item.Address}</td>
                    <td><img src="${imageBase64}" width="100"/></td>
                    <td>${item.Date}</td>
                    <td><a href='#' onclick='delFace()'> Delete </a></td>
                </tr>
            `;

            tableBody.innerHTML += row;
        });

    } catch (error) {
        console.error("Error loading data:", error);
    }
}
window.delReg = async function () {

    if (!confirm("Are you sure to delete?")) return;

    const res = await fetch(`${baseUrl}/api/face/del_reg/${data.userId}`, {
        method: "DELETE"
    });

    if (res.ok) {
        window.location.href = "registration.html";
    } else {
        alert("Delete failed");
    }
}
window.loadRegistration = async function (userId) {

    try {
        const response = await fetch(`${baseUrl}/api/face/regbiometric/${userId}`);

        if (!response.ok) {
            return;
        }

        const data = await response.json();
        const tableBody = document.getElementById("tableBody_registration");
        tableBody.innerHTML = ""; // clear old data
        
        data.forEach(item => {

            const row = `
                <tr>
                    <td>${item.userID}</td>
                    <td>${item.name}</td>
                    <td>${item.address}</td>
                    <td>${item.date}</td>
                    <td><a href='#' onclick='delReg()'> Delete </a></td>
                </tr>
            `;

            tableBody.innerHTML += row;
        });

    } catch (error) {
        console.error("Error loading data:", error);
    }
}


/////////////////////////////////////////////////////////////////////////////////////////////////////////////palm vein//////////////////////////////////////////////

function processInBackground(url, canvasId) {
    return new Promise((resolve) => {
        const img = new Image();
        img.crossOrigin = "anonymous";

        img.onload = () => {
            const canvas = document.getElementById(canvasId);
            const ctx = canvas.getContext("2d");

            canvas.width = img.width;
            canvas.height = img.height;

            ctx.drawImage(img, 0, 0);

            const imageData = ctx.getImageData(0, 0, canvas.width, canvas.height);
            const data = imageData.data;

            ctx.putImageData(imageData, 0, 0);
            resolve(canvas);
        };

        const sep = url.includes("?") ? "&" : "?";
        img.src = url + sep + "t=" + Date.now();
    });
}


    let previewTimer;

    window.startPreview = function () {
        if (previewTimer) return;

        previewTimer = setInterval(async () => {
            await processInBackground(
                `${baseUrl}/api/palm/previewrgb`,
                "palm1"
            );

            await processInBackground(
                `${baseUrl}/api/palm/previewir`,
                "palm2"
            );
        }, 200);
    };

    window.stopPreview = function () {
        if (previewTimer) {
            clearInterval(previewTimer);
            previewTimer = null;
        }
    }

    window.setStatus = function (msg) {
        document.getElementById("status").innerText = msg;
    }

    window.startpalm = async function () {
        const res = await fetch(`${baseUrl}/api/palm/start-palm`);
        setStatus(await res.text());
        startPreview();
    }
    window.finishpalm = async function () {
        const res = await fetch(`${baseUrl}/api/palm/finish-palm`);
        setStatus(await res.text());
        stopPreview();
    }
    window.capturePalm = async function () {
        const res = await fetch(`${baseUrl}/api/palm/capture-frame`);
        setStatus(await res.text());
    }

    window.EnrollPalm = async function () {

        const canvasRgb = document.getElementById("palm1");
        const canvasIr = document.getElementById("palm2");

        const blobRgb = await new Promise(resolve =>
            canvasRgb.toBlob(resolve, "image/png")
        );

        const blobIr = await new Promise(resolve =>
            canvasIr.toBlob(resolve, "image/png")
        );

        const formData = new FormData();
        formData.append("image_rgb", blobRgb, "rgb.png");
        formData.append("image_ir", blobIr, "ir.png");
        formData.append("userId", data.userId);

        const res = await fetch(`${baseUrl}/api/palm/enroll`, {
            method: "POST",
            body: formData
        });

        if (res.ok) {
            const json = await res.json();
            console.log(json);
            loadPalmVein(data.userId);
        } else {
            alert("Enroll failed");
        }
    };

    window.delPalm = async function () {

        if (!confirm("Are you sure to delete?")) return;

        const res = await fetch(`${baseUrl}/api/palm/del_palm/${data.userId}`, {
            method: "DELETE"
        });

        if (res.ok) {
            loadPalmVein(data.userId);
        } else {
            alert("Delete failed");
        }
    }

    window.loadPalmVein = async function (userId) {

        try {
            const response = await fetch(`${baseUrl}/api/palm/palmbiometric/${userId}`);

            if (!response.ok) {
                return;
            }

            const data = await response.json();
            const tableBody = document.getElementById("tableBody_palm");
            tableBody.innerHTML = ""; // clear old data

            data.forEach(item => {

                const imageBase64_ir = `data:image/jpeg;base64,${item.Image_ir}`;
                const imageBase64_rgb = `data:image/jpeg;base64,${item.Image_rgb}`;
                const row = `
                    <tr>
                        <td>${item.UserID}</td>
                        <td>${item.Name}</td>
                        <td>${item.Address}</td>
                        <td><img src="${imageBase64_ir}" width="100"/></td>
                        <td><img src="${imageBase64_rgb}" width="100"/></td>
                        <td>${item.Date}</td>
                        <td><a href='#' onclick='delPalm()' > Delete </a></td>
                    </tr>
                `;

                tableBody.innerHTML += row;
            });

        } catch (error) {
            console.error("Error loading data:", error);
        }
    }
////////////////////////////////////////////////////////////////////////////////Passport OCR//////////////////////////////////////////////////////////////////

/*let currentStream;
window.listCameras = async function() {
    const devices = await navigator.mediaDevices.enumerateDevices();
    return devices.filter(d => d.kind === "videoinput");
}

window.startCameraById = async function(deviceId) {
    if (currentStream) {
        currentStream.getTracks().forEach(t => t.stop());
    }

    currentStream = await navigator.mediaDevices.getUserMedia({
        video: { deviceId: { exact: deviceId } }
    });

    document.getElementById("cam").srcObject = currentStream;
}
window.initCameraSelect = async function() {
    const cams = await listCameras();
    const select = document.getElementById("cameraSelect");

    cams.forEach(cam => {
        const opt = document.createElement("option");
        opt.value = cam.deviceId;
        opt.text = cam.label || `Camera ${select.length + 1}`;
        select.appendChild(opt);
    });
}

window.applyCamera = async function() {
    const deviceId = document.getElementById("cameraSelect").value;
    startCameraById(deviceId);
}*/

let isRunning = false;
window.takeOCR = async function () {

    if (isRunning) return;
    isRunning = true;

    const cameraCanvas = document.getElementById("camera");
    const canvas = document.getElementById("canvas");
    const ctx = canvas.getContext("2d");

    let counter = 0;
    const maxRetry = 20;

    while (counter < maxRetry) {

        canvas.width = cameraCanvas.width;
        canvas.height = cameraCanvas.height;

        ctx.drawImage(cameraCanvas, 0, 0);

        const blob = await new Promise(resolve =>
            canvas.toBlob(resolve, "image/jpeg", 0.9)
        );

        const formData = new FormData();
        formData.append("image", blob, "capture.jpg");

        try {

            const res = await fetch(`${baseUrl}/api/ocr/mrz_img`, {
                method: "POST",
                body: formData
            });

            if (res.ok) {

                const json = await res.json();

                document.getElementById("resultImage").src =
                    "data:image/jpeg;base64," + json.image;

                document.getElementById("resultJson").textContent =
                    JSON.stringify(json.parsed, null, 2);

                console.log("MRZ detected!");
                break;
            }

        } catch (err) {
            console.log("Error:", err);
        }

        counter++;

        document.getElementById("resultJson").textContent =
            "Retry OCR: " + counter;

        await new Promise(r => setTimeout(r, 500));
    }

    if (counter >= maxRetry) {
        document.getElementById("resultJson").textContent =
            "MRZ not detected after multiple attempts.";
    }

    isRunning = false;
};

///////////////////////////////////////////////////////////////////////////////Passport NFC///////////////////////////////////////////////////////////

window.sendBAC = async function () {

    const nomor_document = document.getElementById("docNumber").value;
    const dob = document.getElementById("dob").value;
    const doe = document.getElementById("doe").value;

    if (!nomor_document || !dob || !doe) {
        alert("Please fill all fields");
        return;
    }

    const formData = new FormData();
    formData.append("nomor_document", nomor_document);
    formData.append("dob", dob);
    formData.append("doe", doe);

    try {
        const res = await fetch(`${baseUrl}/api/nfc/BACKey`, {
            method: "POST",
            body: formData
        });

        const result = await res.json();

        if (res.ok) {
           setStatus(result.message);
        } else {
            alert("BAC failed");
        }

    } catch (err) {
        console.error(err);
        alert("Server error");
    }
}

window.startNFC = async function () {
    const res = await fetch(`${baseUrl}/api/nfc/start`);
    setStatus(await res.text());
}
window.stopNFC = async function () {
    const res = await fetch(`${baseUrl}/api/nfc/stop`);
    setStatus(await res.text());
}

window.getMRZ = async function () {
    const res = await fetch(`${baseUrl}/api/nfc/mrz`);
    const text = await res.text();
    document.getElementById("mrz").textContent = text;
}

window.getImage = function () {
    const img = document.getElementById("face");
    img.onload = () => console.log("Image loaded");
    img.onerror = () => console.error("Failed to load image");
    img.src = `${baseUrl}/api/nfc/image?ts=${Date.now()}`;
};
/////////////////////////////////////////////////////////////////////////////Thalles scanner//////////////////////////////////////////////////////////

window.startScanner = async function() {
    await fetch(`${baseUrl}/api/scanner_t10k/scanner_start`);
}

window.stopScanner = async function() {
    await fetch(`${baseUrl}/api/scanner_t10k/scanner_finish`);
}

window.loadMrz = async function() {
    const res = await fetch(`${baseUrl}/api/scanner_t10k/Data_mrz_ocr`);
    const json = await res.json();

    document.getElementById("mrzResult").textContent =
        JSON.stringify(json, null, 2);
}
window.loadDG = async function () {
    const res = await fetch(`${baseUrl}/api/scanner_t10k/Data_mrz_nfc`);
    const json = await res.json();

    document.getElementById("mrzResult").textContent =
        JSON.stringify(json, null, 2);
}
window.showImagesScanner = function () {

    const ts = new Date().getTime();

    document.getElementById("nfcImg").src =
        `${baseUrl}/api/scanner_t10k/Img_nfc?ts=${ts}`;

    setTimeout(() => {
        document.getElementById("uvImg").src =
            `${baseUrl}/api/scanner_t10k/Img_uv?ts=${ts}`;
    }, 500);

    setTimeout(() => {
        document.getElementById("ocrImg").src =
            `${baseUrl}/api/scanner_t10k/Img_ocr?ts=${ts}`;
    }, 1000);

    setTimeout(() => {
        document.getElementById("rgbImg").src =
            `${baseUrl}/api/scanner_t10k/Img_rgb?ts=${ts}`;
    }, 1500);

}
////////////////////////////////////////////////////////////////////Signature//////////////////////////////////////////////

window.initSignature = function () {
    const canvas = document.getElementById("signature");
    if (!canvas) return;

    const ctx = canvas.getContext("2d");
    let drawing = false;

    function getPosition(e) {
        const rect = canvas.getBoundingClientRect();
        if (e.touches) {
            return {
                x: e.touches[0].clientX - rect.left,
                y: e.touches[0].clientY - rect.top
            };
        }
        return {
            x: e.clientX - rect.left,
            y: e.clientY - rect.top
        };
    }

    function startDraw(e) {
        e.preventDefault();
        drawing = true;
        const pos = getPosition(e);
        ctx.beginPath();
        ctx.moveTo(pos.x, pos.y);
    }

    function endDraw(e) {
        e.preventDefault();
        drawing = false;
        ctx.closePath();
    }

    function draw(e) {
        if (!drawing) return;
        e.preventDefault();
        const pos = getPosition(e);
        ctx.lineTo(pos.x, pos.y);
        ctx.strokeStyle = "black";
        ctx.lineWidth = 2;
        ctx.lineCap = "round";
        ctx.stroke();
    }

    canvas.addEventListener("mousedown", startDraw);
    canvas.addEventListener("mouseup", endDraw);
    canvas.addEventListener("mousemove", draw);

    canvas.addEventListener("touchstart", startDraw);
    canvas.addEventListener("touchend", endDraw);
    canvas.addEventListener("touchmove", draw);

    window.clearCanvas = function () {
        ctx.clearRect(0, 0, canvas.width, canvas.height);
    }
    window.delSign = async function () {

        if (!confirm("Are you sure to delete?")) return;

        const res = await fetch(`${baseUrl}/api/palm/del_sign/${data.userId}`, {
            method: "DELETE"
        });

        if (res.ok) {
            loadSignature(data.userId);
        } else {
            alert("Delete failed");
        }
    }
    window.saveSignature = async function () {

        if (!canvas) return alert("Canvas not found");

        const blob = await new Promise(resolve =>
            canvas.toBlob(resolve, "image/png")
        );

        if (!blob) return alert("Failed to capture signature");

        const formData = new FormData();
        formData.append("image", blob, "signature.png");
        formData.append("userId", data.userId);

        try {
            const res = await fetch(`${baseUrl}/api/palm/enroll_sign`, {
                method: "POST",
                body: formData
            });

            if (!res.ok) {
                const text = await res.text();
                console.error(text);
                return alert("Enroll failed");
            }

            const json = await res.json();
            console.log(json);

            loadSignature(data.userId);
            clearCanvas();

        } catch (err) {
            console.error(err);
            alert("Server error");
        }
    };

    window.loadSignature = async function (userId) {

        try {
            const response = await fetch(`${baseUrl}/api/palm/signbiometric/${userId}`);

            if (!response.ok) {
                return;
            }

            const data = await response.json();
            const tableBody = document.getElementById("tableBody_signature");
            tableBody.innerHTML = ""; // clear old data

            data.forEach(item => {

                const imageBase64 = `data:image/jpeg;base64,${item.Image}`;
                const row = `
                    <tr>
                        <td>${item.UserID}</td>
                        <td>${item.Name}</td>
                        <td>${item.Address}</td>
                        <td><img src="${imageBase64}" width="100"/></td>
                        <td>${item.Date}</td>
                        <td><a href='#' onclick='delSign()' > Delete </a></td>
                    </tr>
                `;

                tableBody.innerHTML += row;
            });

        } catch (error) {
            console.error("Error loading data:", error);
        }
    }
}
/////////////////////////////////////////////////////////////////////////////////////////////Finger Print////////////////////////////////

let deviceOpened = false;
let capturing = false;

window.loadFinger = async function (userId) {

    try {
        const response = await fetch(`${baseUrl}/api/fingerprint/fingerimage/${userId}`);

        if (!response.ok) {
            return;
        }

        const data = await response.json();
        const tableBody = document.getElementById("tableBody_finger");
        tableBody.innerHTML = ""; // clear old data

        data.forEach(item => {

            const imageBase64 = `data:image/jpeg;base64,${item.Image}`;
            const row = `
                <tr>
                    <td>${item.UserID}</td>
                    <td>${item.Name}</td>
                    <td>${item.Address}</td>
                    <td><img src="${imageBase64}" width="100"/></td>
                    <td>${item.Date}</td>
                    <td><a href='#' onclick='delFinger()'> Delete </a></td>
                </tr>
            `;

            tableBody.innerHTML += row;
        });

    } catch (error) {
        console.error("Error loading data:", error);
    }
}
window.delFinger = async function () {

    if (!confirm("Are you sure to delete?")) return;

    const res = await fetch(`${baseUrl}/api/fingerprint/del_finger/${data.userId}`, {
        method: "DELETE"
    });

    if (!res.ok) {

        alert("Delete failed");
    }
}
window.onStart_match = async function () {

    const res = await fetch(`${baseUrl}/api/fingerprint/opendevice`, { method: "POST" });
    const json = await res.json();
    if (json.success) {
        console.log("device fp opened")
        deviceOpened = true;
    }

    function addFingerCard(data) {

        const container = document.getElementById("fingerContainer");

        const card = document.createElement("div");

        card.style.border = "1px solid #ccc";
        card.style.padding = "6px";
        card.style.textAlign = "center";
        card.style.background = "#fafafa";
        card.style.borderRadius = "6px";

        card.innerHTML = `
        <div style="font-size:12px;font-weight:bold">
            Finger ${data.fingerIndex}
        </div>

        <img src="data:image/bmp;base64,${data.image}"
             style="width:100%;max-height:120px;object-fit:contain"/>

        <div style="font-size:11px">
            NFIQ: ${data.nfiq}
        </div>
    `;

        container.appendChild(card);

    }

    const capturedFingers = {};

    async function refreshFingerCaptured() {

        try {

            const res = await fetch("/api/fingerprint/finger-captured");

            if (!res.ok) return;

            const data = await res.json();

            data.forEach(f => {

                if (capturedFingers[f.fingerIndex]) return;

                capturedFingers[f.fingerIndex] = true;

                addFingerCard(f);

            });

        }
        catch (err) {

            console.error(err);

        }

        setTimeout(refreshFingerCaptured, 700);

    }

    const canvas = document.getElementById("fingerprint_img");
    const ctx = canvas.getContext("2d");

    async function refreshPreview() {
        try {
            const res = await fetch("/api/fingerprint/preview");

            if (res.ok) {
                const blob = await res.blob();
                const img = new Image();

                img.onload = () => {
                    ctx.clearRect(0, 0, canvas.width, canvas.height);
                    ctx.drawImage(img, 0, 0, canvas.width, canvas.height);
                    URL.revokeObjectURL(img.src);
                };

                img.src = URL.createObjectURL(blob);
            }
        } catch (err) {
            console.error(err);
        }
        setTimeout(refreshPreview, 500);
    }

    document.getElementById("btnStart").addEventListener("click", async () => {
        document.getElementById("fingerprint_img").innerHTML = "";
        document.getElementById("fingerContainer").innerHTML = "";
        const mode = parseInt(document.getElementById("captureMode").value);

        if (mode === 5) {
            alert("StartCapture tidak mendukung TenFinger");
            return;
        }

        capturing = true;

        await fetch(`${baseUrl}/api/fingerprint/startcapture`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
                mode: mode,
                nMissingFinger: 0
            })
        });

        refreshPreview();
    });

    document.getElementById("btnStop").addEventListener("click", async () => {

        capturing = false;

        await fetch(`${baseUrl}/api/fingerprint/stopcapture`, {
            method: "POST"
        });
    });



    /* ================= VERIFY ================= */

    document.getElementById("btnVerify").addEventListener("click", async () => {

        capturing = true;
        document.getElementById("fingerprint_img").innerHTML = "";
        document.getElementById("fingerContainer").innerHTML = "";
        Object.keys(capturedFingers).forEach(k => delete capturedFingers[k]);
        const mode = parseInt(document.getElementById("captureMode").value);
        const res = await fetch(`${baseUrl}/api/fingerprint/verify`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
                captureType: mode,
                missingFinger: 0,
                featureFormat: 0
            })
        });
        refreshPreview();
        refreshFingerCaptured();
        const json = await res.json();
        document.getElementById("face_userId").textContent = json.UserID;
        document.getElementById("face_name").textContent = json.Name;
        document.getElementById("face_address").textContent = json.Address;
        document.getElementById("resultJson").innerText = "Success";

        const canvas = document.getElementById("canvas");
        const ctx = canvas.getContext("2d");
        const img = new Image();
        img.onload = function () {
            ctx.clearRect(0, 0, canvas.width, canvas.height);
            ctx.drawImage(img, 0, 0, canvas.width, canvas.height);
        };

        img.src = "data:image/bmp;base64," + json.Image;
    });
}
window.initFinger = function () {

    const canvas = document.getElementById("fingerprint_img");
    const ctx = canvas.getContext("2d");

    async function refreshPreview() {
        try {
            const res = await fetch("/api/fingerprint/preview");

            if (res.ok) {
                const blob = await res.blob();
                const img = new Image();

                img.onload = () => {
                    ctx.clearRect(0, 0, canvas.width, canvas.height);
                    ctx.drawImage(img, 0, 0, canvas.width, canvas.height);
                    URL.revokeObjectURL(img.src);
                };

                img.src = URL.createObjectURL(blob);
            }
        } catch (err) {
            console.error(err);
        }
        setTimeout(refreshPreview, 500);
    }

    /* ================= DEVICE ================= */

    document.body.querySelector('#btnOpen').addEventListener("click", async () => {

        const res = await fetch(`${baseUrl}/api/fingerprint/opendevice`, { method: "POST" });
        const json = await res.json();
        if (json.success) {
            deviceOpened = true;
            document.getElementById("deviceStatus").innerText = "Device: OPENED";
        }

    });

    document.getElementById("btnClose").addEventListener("click", async () => {

        const res = await fetch(`${baseUrl}/api/fingerprint/closedevice`, { method: "POST" });
        const json = await res.json();

        if (json.success) {
            deviceOpened = false;
            document.getElementById("deviceStatus").innerText = "Device: CLOSED";
        }
    });

    /* ================= START CAPTURE ================= */

    document.getElementById("btnStart").addEventListener("click", async () => {

        const mode = parseInt(document.getElementById("mode").value);

        if (mode === 5) {
            alert("StartCapture tidak mendukung TenFinger");
            return;
        }

        capturing = true;

        await fetch(`${baseUrl}/api/fingerprint/startcapture`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
                mode: mode,
                nMissingFinger: 0
            })
        });

        refreshPreview();
    });

    /* ================= STOP CAPTURE ================= */

    document.getElementById("btnStop").addEventListener("click", async () => {

        capturing = false;

        await fetch(`${baseUrl}/api/fingerprint/stopcapture`, {
            method: "POST"
        });
    });

    /* ================= ENROLL ================= */

    document.getElementById("btnEnroll").addEventListener("click", async () => {

        const Mode = parseInt(document.getElementById("mode").value);
        capturing = true;

        if (Mode === 3) {
            alert("Enroll tidak boleh OneFinger");
            return;
        }

        const res = await fetch(`${baseUrl}/api/fingerprint/startenroll`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
                captureType: Mode,
                missingFinger: 0,
                featureFormat: 0,
                UserId: parseInt(data.userId)
            })
        });
        const json = await res.json();
        console.log("Enroll API:", json);

        refreshPreview();

        if (!res.ok) {
            console.error("Validation errors:", json.errors);
        }

    });

};
/////////////////////////////////////////////////////////////////////////////////////////////Thermal Print////////////////////////////////

window.printText = async function () {
    const Text1 = document.getElementById("txtText").value;
    console.log(Text1);
    const response = await fetch(`${baseUrl}/api/printer/print-text`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(Text1)
    });

    showResult(await response.json());
}

window.printQR = async function () {
    const qr = document.getElementById("txtQR").value;

    const response = await fetch(`${baseUrl}/api/printer/print-qrcode`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(qr)
    });

    showResult(await response.json());
}

window.printBarcode = async function () {
    const barcode = document.getElementById("txtBarcode").value;
    console.log(barcode);

    const response = await fetch(`${baseUrl}/api/printer/print-barcode`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(barcode)
    });

    showResult(await response.json());
}

window.printSample = async function () {
    const response = await fetch(`${baseUrl}/api/printer/print-sample`, {
        method: "POST"
    });

    showResult(await response.json());
}

function showResult(result) {
    document.getElementById("result").innerText =
        "Status: " + (result.success ? "SUCCESS" : "FAILED") +
        " | Message: " + result.message;
}

/////////////////////////////////////////////////////////////////////////////////////////////Doc OCR////////////////////////////////
let polygon = null;
let draggingPointIndex = -1;

window.DocCamera = async function () {
    try {

        await navigator.mediaDevices.getUserMedia({ video: true });
        const devices = await navigator.mediaDevices.enumerateDevices();
        const cameras = devices.filter(device => device.kind === "videoinput");

        cameras.forEach((cam, index) => {
            console.log(index, cam.label, cam.deviceId);
        });
        //const czur = cameras.find(c => c.label.includes("CZUR"));
        //const czur = cameras.find(c => c.label.includes("Logi C270"));
        const czur = cameras.find(c => c.label.includes("CZUR"));
        const stream = await navigator.mediaDevices.getUserMedia({
            video: {
                deviceId: { exact: czur.deviceId },
                width: { ideal: 3264 },
                height: { ideal: 2448 }
            }
        });

        const video = document.getElementById("camera");
        video.srcObject = stream;

        video.onloadedmetadata = () => {
            startDetection();
        };
    } catch (err) {
        console.error("Camera error:", err);
        alert("Camera access denied or not available");
    }
}

window.stopDocCamera = function () {
    const video = document.getElementById("camera");
    const stream = video.srcObject;

    if (stream) {
        stream.getTracks().forEach(track => track.stop());
        video.srcObject = null;
    }
}

let isRun = false;
window.takeDocOCR = async function () {

    if (isRun) return;
    isRun = true;

    const resultCanvas = document.getElementById("resultCanvas");
    const ctx = resultCanvas.getContext("2d");
    sharpen(ctx, resultCanvas.width, resultCanvas.height);
    increaseContrast(ctx, resultCanvas.width, resultCanvas.height);

    let counter = 0;
    const maxRetry = 2;

    while (counter < maxRetry) {

        const blob = await new Promise(resolve =>
            resultCanvas.toBlob(resolve, "image/jpeg", 0.9)
        );

        const formData = new FormData();
        formData.append("image", blob, "capture.jpg");

        try {

            const res = await fetch(`${baseUrl}/api/ocr/doc_img`, {
                method: "POST",
                body: formData
            });

            if (res.ok) {

                const json = await res.json();

                document.getElementById("resultImage").src = "data:image/jpeg;base64," + json.image;
                document.getElementById("resultJson").textContent = json.raw;

                console.log("Document detected!");
                break;
            }

        } catch (err) {
            console.log("Error:", err);
        }

        counter++;

        document.getElementById("resultJson").textContent =
            "Retry OCR: " + counter;

        await new Promise(r => setTimeout(r, 500));
    }

    if (counter >= maxRetry) {
        document.getElementById("resultJson").textContent =
            "Document can not read.";
    }

    isRun = false;
}

window.takeBarcodeQrOCR = async function () {

    if (isRun) return;
    isRun = true;

    const resultCanvas = document.getElementById("resultCanvas");
    const ctx = resultCanvas.getContext("2d");
    sharpen(ctx, resultCanvas.width, resultCanvas.height);
    increaseContrast(ctx, resultCanvas.width, resultCanvas.height);

    let counter = 0;
    const maxRetry = 2;

    while (counter < maxRetry) {

        const blob = await new Promise(resolve =>
            resultCanvas.toBlob(resolve, "image/jpeg", 0.9)
        );

        const formData = new FormData();
        formData.append("image", blob, "capture.jpg");

        try {

            const res = await fetch(`${baseUrl}/api/ocr/BarcodeQr_img`, {
                method: "POST",
                body: formData
            });

            if (res.ok) {

                const json = await res.json();

                if (json.success) {
                    document.getElementById("resultJson").textContent =
                        json.text + " (" + json.format + ")";
                    console.log("Barcode detected!");
                    break;
                } else {
                    document.getElementById("resultJson").textContent = json.message;
                }
                break;
            }

        } catch (err) {
            console.log("Error:", err);
        }

        counter++;

        document.getElementById("resultJson").textContent ="Retry OCR: " + counter;

        await new Promise(r => setTimeout(r, 500));
    }

    if (counter >= maxRetry) {
        document.getElementById("resultJson").textContent =
            "Document can not read.";
    }

    isRun = false;
}
let dragOffset = { x: 0, y: 0 };
window.startDetection = function () {
    const video = document.getElementById("camera");
    const canvas = document.getElementById("canvas");
    const ctx = canvas.getContext("2d");

    canvas.addEventListener("mousedown", (e) => {
        if (!polygon) return;

        const pos = getMousePos(canvas, e);

        let minDist = Infinity;
        draggingPointIndex = -1;

        polygon.forEach((p, i) => {
            const dist = Math.hypot(p.x - pos.x, p.y - pos.y);

            if (dist < minDist && dist < 40) {
                minDist = dist;
                draggingPointIndex = i;

                dragOffset.x = p.x - pos.x;
                dragOffset.y = p.y - pos.y;
            }
        });

        console.log("Selected point:", draggingPointIndex);
    });

    canvas.addEventListener("mousemove", (e) => {
        if (draggingPointIndex === -1 || !polygon) return;

        const pos = getMousePos(canvas, e);

        polygon[draggingPointIndex].x =
            Math.max(0, Math.min(canvas.width, pos.x + dragOffset.x));

        polygon[draggingPointIndex].y =
            Math.max(0, Math.min(canvas.height, pos.y + dragOffset.y));
    });
    canvas.addEventListener("mouseup", () => {
        draggingPointIndex = -1;
    });

    canvas.addEventListener("mouseleave", () => {
        draggingPointIndex = -1;
    });

    function detect() {
        if (video.videoWidth === 0 || video.videoHeight === 0) {
            requestAnimationFrame(detect);
            return;
        }

        //canvas.width = video.videoWidth;
        //canvas.height = video.videoHeight;

        canvas.width = 800;
        canvas.height = 600;

        ctx.clearRect(0, 0, canvas.width, canvas.height);
        ctx.drawImage(video, 0, 0, canvas.width, canvas.height);

        //sharpen(ctx, canvas.width, canvas.height);
        //increaseContrast(ctx, canvas.width, canvas.height);

        if (!polygon) {
            const imageData = ctx.getImageData(0, 0, canvas.width, canvas.height);
            polygon = detectEdges(imageData);
        }
        const edges = polygon;

        if (edges) {
            drawPolygon(ctx, edges);
            const rect = getBoundingRect(edges);
            const resultCanvas = document.getElementById("resultCanvas");
            cropFromRect(video, rect, resultCanvas, canvas);
        }
        requestAnimationFrame(detect);
    }
    detect();
};
function increaseContrast(ctx, width, height) {
    const imageData = ctx.getImageData(0, 0, width, height);
    const data = imageData.data;

    const factor = 1.5; // increase contrast

    for (let i = 0; i < data.length; i += 4) {
        data[i] = 128 + factor * (data[i] - 128);     // R
        data[i + 1] = 128 + factor * (data[i + 1] - 128); // G
        data[i + 2] = 128 + factor * (data[i + 2] - 128); // B
    }

    ctx.putImageData(imageData, 0, 0);
}
function sharpen(ctx, width, height) {
    const imageData = ctx.getImageData(0, 0, width, height);
    const data = imageData.data;

    const kernel = [
        0, -1, 0,
        -1, 5, -1,
        0, -1, 0
    ];

    const copy = new Uint8ClampedArray(data);

    for (let y = 1; y < height - 1; y++) {
        for (let x = 1; x < width - 1; x++) {

            for (let c = 0; c < 3; c++) {
                let sum = 0;

                for (let ky = -1; ky <= 1; ky++) {
                    for (let kx = -1; kx <= 1; kx++) {

                        const i = ((y + ky) * width + (x + kx)) * 4 + c;
                        const k = kernel[(ky + 1) * 3 + (kx + 1)];

                        sum += copy[i] * k;
                    }
                }

                const i = (y * width + x) * 4 + c;
                data[i] = Math.min(255, Math.max(0, sum));
            }
        }
    }

    ctx.putImageData(imageData, 0, 0);
}
function detectEdges(imageData) {
    const w = imageData.width;
    const h = imageData.height;

    if (!polygon) {
        polygon = [
            { x: w * 0.15, y: h * 0.32 },
            { x: w * 0.85, y: h * 0.32 },
            { x: w * 0.85, y: h * 0.9 },
            { x: w * 0.15, y: h * 0.9 }
        ];
    }

    return polygon;
}

function drawPolygon(ctx, points) {
    ctx.strokeStyle = "lime";
    ctx.lineWidth = 3;

    ctx.beginPath();
    ctx.moveTo(points[0].x, points[0].y);

    for (let i = 1; i < points.length; i++) {
        ctx.lineTo(points[i].x, points[i].y);
    }

    ctx.closePath();
    ctx.stroke();

    // 🔥 draw draggable points
    for (let p of points) {
        ctx.fillStyle = "red";
        ctx.beginPath();
        ctx.arc(p.x, p.y, 8, 0, Math.PI * 2);
        ctx.fill();
    }
}
function getBoundingRect(points) {
    const xs = points.map(p => p.x);
    const ys = points.map(p => p.y);

    const minX = Math.max(0, Math.min(...xs));
    const maxX = Math.max(...xs);
    const minY = Math.max(0, Math.min(...ys));
    const maxY = Math.max(...ys);

    let width = maxX - minX;
    let height = maxY - minY;

    // 🔥 CRITICAL FIX
    const MIN_SIZE = 20;

    if (width < MIN_SIZE) width = MIN_SIZE;
    if (height < MIN_SIZE) height = MIN_SIZE;

    return { x: minX, y: minY, width, height };
}

function cropFromRect(video, rect, resultCanvas, previewCanvas) {
    const ctx = resultCanvas.getContext("2d");

    const scaleX = video.videoWidth / previewCanvas.width;
    const scaleY = video.videoHeight / previewCanvas.height;

    const sx = rect.x * scaleX;
    const sy = rect.y * scaleY;
    const sw = rect.width * scaleX;
    const sh = rect.height * scaleY;

    if (sw < 20 || sh < 20) return;

    resultCanvas.width = sw * 2;
    resultCanvas.height = sh * 2;

    ctx.drawImage(video, sx, sy, sw, sh, 0, 0, resultCanvas.width, resultCanvas.height);
}
function getMousePos(canvas, evt) {
    const rect = canvas.getBoundingClientRect();

    const scaleX = canvas.width / rect.width;
    const scaleY = canvas.height / rect.height;

    return {
        x: (evt.clientX - rect.left) * scaleX,
        y: (evt.clientY - rect.top) * scaleY
    };
}
///////////////////////////////////////////////////////// Battery ////////////////////////////////////////
window.GetBattery = async function () {
    try {
        const res = await fetch(`${baseUrl}/api/face/battery`);

        if (!res.ok) {
            console.log("API error:", res.status);
            return;
        }
        const data = await res.json();
        document.getElementById("Battery_persen").innerText = data.percent ?? 0;
        //.getElementById("Battery_flag").innerText = data.batteryFlag ?? 0
        //document.getElementById("Battery_value").innerText = data.pluggedIn ?? false;
        document.getElementById("Battery_value").innerText = data.percent ?? false;

        console.log("Battery data:", data);
    }catch (err) {
        console.error("Error loading dashboard:", err);
    }
};