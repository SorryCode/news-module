// Візуальний редактор основного тексту (TinyMCE) з базовим форматуванням:
// жирний, курсив, списки, посилання. Якщо TinyMCE не завантажився (немає доступу до CDN),
// форма працює зі звичайним текстовим полем.
(function () {
  if (!window.tinymce) {
    return;
  }

  window.tinymce.init({
    selector: 'textarea.rich-text',
    license_key: 'gpl',
    menubar: false,
    branding: false,
    promotion: false,
    height: 420,
    plugins: 'link lists autolink',
    toolbar: 'bold italic | bullist numlist | link | removeformat',
    convert_urls: false,
    relative_urls: false,
    link_default_protocol: 'https'
  });
})();
