// Підтвердження небезпечних дій (наприклад, видалення новини).
// Використовується атрибут data-confirm на формі; інлайн-скрипти не потрібні (сумісно з CSP).
document.addEventListener('submit', function (event) {
  var form = event.target;
  if (form && form.dataset && form.dataset.confirm) {
    if (!window.confirm(form.dataset.confirm)) {
      event.preventDefault();
    }
  }
});
