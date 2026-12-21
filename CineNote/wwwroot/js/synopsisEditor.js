export function initializeEditor(element, initialContent) {
    if (element.__quill) {
        return;
    }

    const quill = new Quill(element, {
        theme: 'snow',
        modules: {
            toolbar: {
                container: [
                    [{
                        'header': [
                            false,
                            '1',
                            '2',
                            '3',
                            '4'
                        ]
                    }],
                    ['bold', 'italic', 'underline'],
                    [{ 'list': 'ordered' }, { 'list': 'bullet' }],
                    ['clean']
                ]
            }
        }
    });

    element.__quill = quill;
    quill.root.innerHTML = initialContent || '';
}

export function getContent(element) {
    if (!element.__quill) {
        return '';
    }
    return element.__quill.root.innerHTML;
}

export function printContent(element) {
    if (!element || !element.__quill) {
        alert('Редактор не загружен.');
        return;
    }

    const content = element.__quill.root.innerHTML;
    const printWindow = window.open('', '_blank');

    if (!printWindow) {
        alert('Разрешите всплывающие окна для сайта.');
        return;
    }

    printWindow.document.write(`
        <!DOCTYPE html>
        <html lang="ru">
        <head>
            <meta charset="UTF-8">
            <title>Печать сцены</title>
            <style>
                @page { size: A4; margin: 2.5cm 2.5cm 2.5cm 3.8cm; }
                body { font-family: "Courier New", Courier, monospace; font-size: 12pt; color: black; }
                p { margin-bottom: 1em; }
                h1 { font-size: 12pt; text-transform: uppercase; margin-top: 1.5em; }
                h2 { font-size: 12pt; text-transform: uppercase; margin-left: 5.7cm; margin-top: 1.5em; }
                h3 { font-size: 12pt; font-style: italic; margin-left: 3.5cm; }
            </style>
        </head>
        <body>
            ${content}
        </body>
        </html>
    `);

    printWindow.document.close();
    printWindow.onload = function () {
        printWindow.focus();
        printWindow.print();
    };
}

export function onContentChange(element, dotNetRef) {
    if (!element || !element.__quill) {
        return;
    }
    const quill = element.__quill;
    quill.on('text-change', function () {
        try {
            dotNetRef.invokeMethodAsync('NotifyChanged');
        } catch (e) {
        }
    });
}
