using System.ComponentModel.DataAnnotations;
using OrderPay.Web.Services.Api;

namespace OrderPay.Web.Models;

public class CheckoutForm
{
    [Required(ErrorMessage = "E-posta zorunlu.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "E-posta")]
    public string CustomerEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Teslim alacak kişi zorunlu.")]
    [StringLength(100, ErrorMessage = "En fazla 100 karakter olabilir.")]
    [Display(Name = "Teslim alacak kişi")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunlu.")]
    [RegularExpression(@"^(\+?90|0)?[\s-]*\(?[1-9]\d{2}\)?[\s-]*\d{3}[\s-]*\d{2}[\s-]*\d{2}$", ErrorMessage = "Geçerli bir telefon girin. Örnek: 0532 123 45 67")]
    [Display(Name = "Telefon")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "İl zorunlu.")]
    [StringLength(50, ErrorMessage = "En fazla 50 karakter olabilir.")]
    [Display(Name = "İl")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "İlçe zorunlu.")]
    [StringLength(50, ErrorMessage = "En fazla 50 karakter olabilir.")]
    [Display(Name = "İlçe")]
    public string District { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açık adres zorunlu.")]
    [StringLength(300, ErrorMessage = "En fazla 300 karakter olabilir.")]
    [Display(Name = "Açık adres")]
    public string AddressLine { get; set; } = string.Empty;
}

public class CheckoutViewModel
{
    public CartViewModel Cart { get; init; } = new();
    public CheckoutForm Form { get; init; } = new();
}

public class PaymentForm
{
    // Sayfa açılırken bir kez üretilir. Kullanıcı "Öde"ye iki kez basarsa ya da istek tekrar gönderilirse
    // aynı anahtar gider ve API ikinci kez para çekmez.
    [Required]
    public string IdempotencyKey { get; set; } = string.Empty;

    [Required(ErrorMessage = "Kart üzerindeki isim zorunlu.")]
    [Display(Name = "Kart üzerindeki isim")]
    public string CardHolderName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Kart numarası zorunlu.")]
    [RegularExpression(@"^[\d ]{12,23}$", ErrorMessage = "Kart numarası sadece rakam içermeli.")]
    [Display(Name = "Kart numarası")]
    public string CardNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ay zorunlu.")]
    [RegularExpression(@"^(0[1-9]|1[0-2])$", ErrorMessage = "Ay 01-12 olmalı.")]
    [Display(Name = "Ay")]
    public string ExpireMonth { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yıl zorunlu.")]
    [RegularExpression(@"^\d{4}$", ErrorMessage = "Yıl 4 haneli olmalı (ör. 2030).")]
    [Display(Name = "Yıl")]
    public string ExpireYear { get; set; } = string.Empty;

    [Required(ErrorMessage = "CVC zorunlu.")]
    [RegularExpression(@"^\d{3,4}$", ErrorMessage = "CVC 3-4 haneli olmalı.")]
    [Display(Name = "CVC")]
    public string Cvc { get; set; } = string.Empty;
}

public class PaymentViewModel
{
    public required OrderDto Order { get; init; }
    public PaymentForm Form { get; init; } = new();
}
