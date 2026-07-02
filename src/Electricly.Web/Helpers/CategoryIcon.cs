namespace Electricly.Web.Helpers;

public static class CategoryIcon
{
    public static string For(string slug) => slug switch
    {
        "kablo-ve-baglanti-elemanlari" => "bi-lightning-charge-fill",
        "aydinlatma" => "bi-lightbulb-fill",
        "anahtar-ve-priz" => "bi-plug-fill",
        "sigorta-ve-salt-malzemeleri" => "bi-shield-fill-check",
        "el-aletleri" => "bi-tools",
        "aku-ve-pil" => "bi-battery-charging",
        _ => "bi-box-seam-fill"
    };
}
