

window.Matching_Face = async function () {
    const ts = new Date().getTime();
    const snapshotRes = await fetch(`${baseUrl}/api/face/snapshot?ts=${ts}`);
    if (!snapshotRes.ok) {
        console.log("Snapshot failed");
        return;
    }

    const blob = await snapshotRes.blob();
    const formData = new FormData();
    formData.append("frame1", blob, "capture.png"); // FIXED NAME
    formData.append("frame", blob, "capture.png");

    const res = await fetch(`${baseUrl}/api/face/Face_match`, {
        method: "POST",
        body: formData
    });

    if (!res.ok) {
        console.log("No match or error");
        return;
    }

    const json = await res.json();

    document.getElementById("face_userId").textContent = json.UserID;
    document.getElementById("face_name").textContent = json.Name;
    document.getElementById("face_address").textContent = json.Address;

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

    const attributes = await fetch(`${baseUrl}/api/face/attributes`, {
        method: "POST",
        body: formData
    });

    if (attributes.ok) {
        const json = await attributes.json();
        document.getElementById("resultJson").textContent = JSON.stringify(json, null, 2);
    }
};

window.Matching_Palm = async function () {

    const res = await fetch(`${baseUrl}/api/palm/Palm_match`, {});

    if (!res.ok) {
        console.log("Error:", await res.text());
        return;
    }

    const json = await res.json();
    console.log("Match result:", json);

    document.getElementById("palm_userId").textContent = json.userID ?? "-";
    document.getElementById("palm_name").textContent = json.name ?? "-";
    document.getElementById("palm_address").textContent = json.address ?? "-";
    document.getElementById("mvalue").textContent = json.v ?? "-";

    const canvas = document.getElementById("canvas");
    const canvasRgb = document.getElementById("palm1");

    const blobRgb = await new Promise(resolve =>
        canvasRgb.toBlob(resolve, "image/png")
    );

    const img = new Image();
    img.src = URL.createObjectURL(blobRgb);

    img.onload = () => {
        const ctx = canvas.getContext("2d");
        canvas.width = img.width;
        canvas.height = img.height;

        ctx.drawImage(img, 0, 0);
        URL.revokeObjectURL(img.src);
        ctx.drawImage(img, 0, 0);
        URL.revokeObjectURL(img.src);
    };
};

window.loadDataPersonal = async function () {

    try {
        const response = await fetch(`${baseUrl}/api/face/data_personal`);

        if (!response.ok) {
            return;
        }

        const data = await response.json();
        const tableBody = document.getElementById("tableBody_personal");
        tableBody.innerHTML = ""; // clear old data

        data.forEach(item => {

            const row = `
                <tr>
                    <td>${item.UserID}</td>
                    <td>${item.Name}</td>
                    <td>${item.Address}</td>
                    <td>${item.Date}</td>
                    <td><a href='#' onclick='delAllPersonal_byuser(${item.UserID})'> Delete </a></td>
                </tr>
            `;

            tableBody.innerHTML += row;
        });

    } catch (error) {
        console.error("Error loading data:", error);
    }
}
window.delAllPersonal = async function () {

    if (!confirm("Are you sure to delete?")) return;

    const res = await fetch(`${baseUrl}/api/face/del_allpersonal`, {
        method: "DELETE"
    });

    if (res.ok) {
        location.reload();
    } else {
        alert("Delete failed");
    }
}
window.delAllPersonal_byuser = async function (userId) {

    if (!confirm("Are you sure to delete?")) return;

    const res = await fetch(`${baseUrl}/api/face/del_allpersonal_byuser/${userId}`, {
        method: "DELETE"
    });

    if (res.ok) {
        location.reload();
    } else {
        alert("Delete failed");
    }
}