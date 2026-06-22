using System.Drawing;
using System.Windows.Forms;

namespace FoundItAdmin.Theme;

public static class AppTheme
{
    // ── Palette ───────────────────────────────────────────────────────────────
    public static readonly Color Navy       = ColorTranslator.FromHtml("#0f2b4c");
    public static readonly Color NavyLight  = ColorTranslator.FromHtml("#1a3d6b");
    public static readonly Color Orange     = ColorTranslator.FromHtml("#e8410a");
    public static readonly Color OrangeHov  = ColorTranslator.FromHtml("#c93408");
    public static readonly Color Cream      = ColorTranslator.FromHtml("#f5f0eb");
    public static readonly Color White      = Color.White;
    public static readonly Color TextDark   = ColorTranslator.FromHtml("#1a1a2e");
    public static readonly Color TextMuted  = ColorTranslator.FromHtml("#6b7280");
    public static readonly Color Border     = ColorTranslator.FromHtml("#ddd8d2");
    public static readonly Color SidebarText = ColorTranslator.FromHtml("#c8d8f0");
    public static readonly Color SidebarActive = ColorTranslator.FromHtml("#e8410a");

    // Status colors
    public static readonly Color StatusPending  = ColorTranslator.FromHtml("#f59e0b");
    public static readonly Color StatusApproved = ColorTranslator.FromHtml("#10b981");
    public static readonly Color StatusRejected = ColorTranslator.FromHtml("#ef4444");

    // ── Typography ────────────────────────────────────────────────────────────
    public static readonly Font FontTitle   = new("Segoe UI", 20f, FontStyle.Bold);
    public static readonly Font FontH2      = new("Segoe UI", 14f, FontStyle.Bold);
    public static readonly Font FontH3      = new("Segoe UI", 11f, FontStyle.Bold);
    public static readonly Font FontBody    = new("Segoe UI", 9.5f);
    public static readonly Font FontSmall   = new("Segoe UI", 8.5f);
    public static readonly Font FontBadge   = new("Segoe UI", 8f, FontStyle.Bold);
    public static readonly Font FontSidebar = new("Segoe UI", 10f);
    public static readonly Font FontSidebarBold = new("Segoe UI", 10f, FontStyle.Bold);
    public static readonly Font FontBtn     = new("Segoe UI", 9.5f, FontStyle.Bold);
    public static readonly Font FontMono    = new("Consolas", 9f);

    // ── Status helpers ────────────────────────────────────────────────────────
    public static string StatusLabel(string status) => status switch
    {
        "pending"  => "En attente",
        "approved" => "Approuvé",
        "rejected" => "Rejeté",
        _          => status
    };

    public static Color StatusColor(string status) => status switch
    {
        "pending"  => StatusPending,
        "approved" => StatusApproved,
        "rejected" => StatusRejected,
        _          => TextMuted
    };

    public static Color StatusBackground(string status) => status switch
    {
        "pending"  => ColorTranslator.FromHtml("#fef3c7"),
        "approved" => ColorTranslator.FromHtml("#d1fae5"),
        "rejected" => ColorTranslator.FromHtml("#fee2e2"),
        _          => Cream
    };
}
