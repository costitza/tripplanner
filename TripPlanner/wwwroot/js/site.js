// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
const mediaTypeSelect = document.getElementById('MediaType');

if (mediaTypeSelect) {
    const toggleMediaInputs = () => {
        const isEmbed = mediaTypeSelect.value === '2';
        document.getElementById('media-file-group').classList.toggle('d-none', isEmbed);
        document.getElementById('media-link-group').classList.toggle('d-none', !isEmbed);
    };

    mediaTypeSelect.addEventListener('change', toggleMediaInputs);
    toggleMediaInputs();
}