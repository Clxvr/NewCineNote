window.cineNoteDownloadFile = (filename, content, mimeType) => {
    const blob = new Blob([content], { type: mimeType || "text/plain;charset=utf-8" });
    const url = URL.createObjectURL(blob);
    const link = document.createElement("a");
    link.href = url;
    link.download = filename;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    setTimeout(() => URL.revokeObjectURL(url), 1000);
};

window.cineNoteDownloadBytes = (filename, base64Data, mimeType) => {
    const byteChars = atob(base64Data);
    const byteNumbers = new Array(byteChars.length);
    for (let i = 0; i < byteChars.length; i++) {
        byteNumbers[i] = byteChars.charCodeAt(i);
    }
    const blob = new Blob([new Uint8Array(byteNumbers)], { type: mimeType || "application/pdf" });
    const url = URL.createObjectURL(blob);
    const link = document.createElement("a");
    link.href = url;
    link.download = filename;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    setTimeout(() => URL.revokeObjectURL(url), 1000);
};

window.cineNotePrintHtml = (docTitle, bodyHtml) => {
    const printWindow = window.open("", "_blank");
    if (!printWindow) {
        alert("Разрешите всплывающие окна для печати сценария.");
        return;
    }

    printWindow.document.write(`
        <!DOCTYPE html>
        <html lang="ru">
        <head>
            <meta charset="UTF-8">
            <title>${docTitle || "Сценарий CineNote"}</title>
            <style>
                @page {
                    size: A4 portrait;
                    margin: 25mm 20mm 25mm 35mm;
                }
                body {
                    font-family: "Courier New", Courier, monospace;
                    font-size: 12pt;
                    line-height: 1.35;
                    color: #000000;
                    margin: 0;
                }
                .title-page {
                    min-height: 235mm;
                    display: flex;
                    flex-direction: column;
                    justify-content: space-between;
                    text-align: center;
                    page-break-after: always;
                    break-after: page;
                }
                .title-center { margin: auto 0; }
                .title-main { font-size: 18pt; font-weight: bold; text-transform: uppercase; margin-bottom: 12px; }
                .title-meta { font-size: 12pt; margin-bottom: 4px; }
                .title-logline { margin-top: 32px; padding: 0 15mm; font-size: 11pt; }
                .title-footer { font-size: 11pt; text-align: left; border-top: 1px solid #cccccc; padding-top: 8px; }
                .scene-block { margin-bottom: 16pt; }
                .slugline { text-transform: uppercase; margin-bottom: 8pt; }
                .action { margin-bottom: 8pt; }
                .character { text-transform: uppercase; margin-top: 10pt; margin-bottom: 2pt; margin-left: 55mm; }
                .parenthetical { margin-left: 40mm; margin-right: 35mm; margin-bottom: 2pt; }
                .dialogue { margin-left: 25mm; margin-right: 25mm; margin-bottom: 8pt; }
            </style>
        </head>
        <body>${bodyHtml}</body>
        </html>
    `);

    printWindow.document.close();
    printWindow.onload = function () {
        printWindow.focus();
        printWindow.print();
    };
};
