using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace NewsModule.Web.Pages;

[IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int? Code { get; set; }

    public string Heading { get; private set; } = "Щось пішло не так";

    public string Text { get; private set; } = "Сталася внутрішня помилка. Спробуйте повторити дію пізніше.";

    public void OnGet()
    {
        // Деталі винятку користувачеві не показуються — вони є лише в журналі.
        switch (Code)
        {
            case 404:
                Heading = "Сторінку не знайдено";
                Text = "Запитану сторінку або новину не знайдено. Можливо, її видалено або ще не опубліковано.";
                break;
            case 403:
                Heading = "Доступ заборонено";
                Text = "У вас немає прав для перегляду цієї сторінки.";
                break;
        }
    }

    public void OnPost() => OnGet();
}
