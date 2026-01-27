window.QuillFunctions = {
    createQuill: function (quillElement, placeholder, readOnly) {
        var options = {
            debug: 'info',
            modules: {
                toolbar: readOnly ? false : [
                    [{ 'header': [1, 2, 3, false] }],
                    ['bold', 'italic', 'underline', 'strike'],
                    [{ 'list': 'ordered' }, { 'list': 'bullet' }],
                    [{ 'color': [] }, { 'background': [] }],
                    ['link', 'clean']
                ]
            },
            placeholder: placeholder,
            readOnly: readOnly,
            theme: 'snow'
        };

        // Initialize Quill and store reference on the element
        quillElement.__quill = new Quill(quillElement, options);
    },
    getQuillHTML: function (quillElement) {
        return quillElement.__quill.root.innerHTML;
    },
    loadQuillContent: function (quillElement, content) {
        if (quillElement.__quill) {
            // Use dangerouslyPasteHTML to set initial content
            const existing = quillElement.__quill.root.innerHTML;
            if (existing !== content) {
                quillElement.__quill.clipboard.dangerouslyPasteHTML(content);
            }
        }
    }
};
