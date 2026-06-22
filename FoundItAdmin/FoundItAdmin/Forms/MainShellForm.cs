using System;
using System.Drawing;
using System.Windows.Forms;
using FoundItAdmin.Controls;
using FoundItAdmin.Theme;
using FoundItAdmin.Views;

namespace FoundItAdmin.Forms;

public class MainShellForm : Form
{
    private Panel _sidebar      = null!;
    private Panel _contentHost  = null!;
    private Label _headerTitle  = null!;
    private Label _pendingBadge = null!;

    private Panel? _activeNavBtn;
    private UserControl? _currentView;

    // Nav items
    private Panel _navAccueil      = null!;
    private Panel _navItems        = null!;   // ← NEW
    private Panel _navReclamations = null!;

    public MainShellForm()
    {
        InitializeComponent();
        NavigateTo("items");   // ← open Items view by default
    }

    private void InitializeComponent()
    {
        Text            = "FoundIt Admin";
        Size            = new Size(1200, 760);
        MinimumSize     = new Size(900, 600);
        StartPosition   = FormStartPosition.CenterScreen;
        BackColor       = AppTheme.Cream;

        // ── Sidebar ────────────────────────────────────────────────────────────
        _sidebar = new Panel
        {
            Width     = 220,
            Dock      = DockStyle.Left,
            BackColor = AppTheme.Navy,
        };

        // Logo
        var logoPanel = new Panel
        {
            Height    = 64,
            Dock      = DockStyle.Top,
            BackColor = AppTheme.Navy,
        };
        var logoText = new Label
        {
            Text      = "FoundIt",
            Font      = new Font("Segoe UI", 16f, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize  = true,
            Location  = new Point(20, 18),
        };
        var orangeDot = new Panel
        {
            BackColor = AppTheme.Orange,
            Size      = new Size(6, 6),
            Location  = new Point(logoText.Right + 2, logoText.Top + 6),
        };
        logoPanel.Controls.Add(logoText);
        logoPanel.Controls.Add(orangeDot);

        var divider = new Panel { Height = 1, Dock = DockStyle.Top, BackColor = AppTheme.NavyLight };

        // Admin info
        var adminPanel = new Panel
        {
            Height    = 56,
            Dock      = DockStyle.Top,
            BackColor = AppTheme.NavyLight,
        };
        var adminName = new Label
        {
            Text      = AppState.CurrentUser?.Name ?? "Admin",
            Font      = AppTheme.FontSidebarBold,
            ForeColor = Color.White,
            AutoSize  = true,
            Location  = new Point(20, 14),
        };
        var adminRole = new Label
        {
            Text      = "Administrateur",
            Font      = AppTheme.FontSmall,
            ForeColor = AppTheme.SidebarText,
            AutoSize  = true,
            Location  = new Point(20, 32),
        };
        adminPanel.Controls.Add(adminName);
        adminPanel.Controls.Add(adminRole);

        var divider2 = new Panel { Height = 1, Dock = DockStyle.Top, BackColor = AppTheme.NavyLight };

        // Nav section label
        var navSection = new Label
        {
            Text      = "NAVIGATION",
            Font      = new Font("Segoe UI", 7.5f, FontStyle.Bold),
            ForeColor = ColorTranslator.FromHtml("#4a6fa5"),
            AutoSize  = false,
            Height    = 32,
            Dock      = DockStyle.Top,
            TextAlign = ContentAlignment.BottomLeft,
            Padding   = new Padding(20, 0, 0, 0),
        };

        // Nav items
        _navAccueil      = MakeNavItem("🏠  Accueil",         "accueil");
        _navItems        = MakeNavItem("📦  Objets trouvés",  "items");         // ← NEW
        _navReclamations = MakeNavItem("📋  Réclamations",    "reclamations");

        _pendingBadge = new Label
        {
            Font      = AppTheme.FontBadge,
            ForeColor = Color.White,
            BackColor = AppTheme.Orange,
            AutoSize  = true,
            Visible   = false,
        };

        var spacer = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.Navy };

        // Logout
        var logoutPanel = new Panel
        {
            Height    = 52,
            Dock      = DockStyle.Bottom,
            BackColor = AppTheme.Navy,
            Cursor    = Cursors.Hand,
        };
        var logoutLabel = new Label
        {
            Text      = "⬅  Déconnexion",
            Font      = AppTheme.FontSidebar,
            ForeColor = AppTheme.SidebarText,
            AutoSize  = true,
            Location  = new Point(20, 16),
        };
        logoutPanel.Controls.Add(logoutLabel);
        logoutPanel.Click      += OnLogout;
        logoutLabel.Click      += OnLogout;
        logoutPanel.MouseEnter += (s, e) => logoutPanel.BackColor = AppTheme.NavyLight;
        logoutPanel.MouseLeave += (s, e) => logoutPanel.BackColor = AppTheme.Navy;

        var dividerBottom = new Panel { Height = 1, Dock = DockStyle.Bottom, BackColor = AppTheme.NavyLight };

        // Add controls top-to-bottom (DockStyle.Top stacks in reverse order of Controls.Add)
        _sidebar.Controls.Add(spacer);
        _sidebar.Controls.Add(_navReclamations);
        _sidebar.Controls.Add(_navItems);           // ← NEW (between Accueil and Réclamations)
        _sidebar.Controls.Add(_navAccueil);
        _sidebar.Controls.Add(navSection);
        _sidebar.Controls.Add(divider2);
        _sidebar.Controls.Add(adminPanel);
        _sidebar.Controls.Add(divider);
        _sidebar.Controls.Add(logoPanel);
        _sidebar.Controls.Add(logoutPanel);
        _sidebar.Controls.Add(dividerBottom);

        // ── Header bar ─────────────────────────────────────────────────────────
        var header = new Panel
        {
            Height    = 56,
            Dock      = DockStyle.Top,
            BackColor = Color.White,
            Padding   = new Padding(24, 0, 24, 0),
        };
        header.Paint += (s, e) =>
        {
            using var pen = new Pen(AppTheme.Border, 1);
            e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
        };
        _headerTitle = new Label
        {
            Font      = AppTheme.FontH2,
            ForeColor = AppTheme.TextDark,
            AutoSize  = true,
        };
        _headerTitle.Location = new Point(24, (header.Height - _headerTitle.PreferredHeight) / 2);
        header.Controls.Add(_headerTitle);
        header.Layout += (s, e) =>
        {
            _headerTitle.Top = (header.Height - _headerTitle.Height) / 2;
        };

        // ── Content host ───────────────────────────────────────────────────────
        _contentHost = new Panel
        {
            Dock      = DockStyle.Fill,
            BackColor = AppTheme.Cream,
        };

        var mainArea = new Panel { Dock = DockStyle.Fill };
        mainArea.Controls.Add(_contentHost);
        mainArea.Controls.Add(header);

        Controls.Add(mainArea);
        Controls.Add(_sidebar);
    }

    private Panel MakeNavItem(string label, string key)
    {
        var p = new Panel
        {
            Height    = 44,
            Dock      = DockStyle.Top,
            BackColor = AppTheme.Navy,
            Cursor    = Cursors.Hand,
            Tag       = key,
        };
        var lbl = new Label
        {
            Text      = label,
            Font      = AppTheme.FontSidebar,
            ForeColor = AppTheme.SidebarText,
            AutoSize  = true,
            Location  = new Point(20, 13),
            Tag       = key,
        };
        var accent = new Panel
        {
            Width     = 3,
            Dock      = DockStyle.Left,
            BackColor = Color.Transparent,
            Tag       = key,
        };

        p.Controls.Add(lbl);
        p.Controls.Add(accent);

        EventHandler activate = (s, e) => NavigateTo(key);
        p.Click   += activate;
        lbl.Click += activate;

        p.MouseEnter += (s, e) => { if (_activeNavBtn != p) p.BackColor = AppTheme.NavyLight; };
        p.MouseLeave += (s, e) => { if (_activeNavBtn != p) p.BackColor = AppTheme.Navy; };

        return p;
    }

    private void SetActiveNav(Panel navBtn)
    {
        foreach (var nb in new[] { _navAccueil, _navItems, _navReclamations })  // ← _navItems added
        {
            bool isActive = nb == navBtn;
            nb.BackColor = isActive ? AppTheme.NavyLight : AppTheme.Navy;

            foreach (Control c in nb.Controls)
                if (c is Panel accentStrip)
                    accentStrip.BackColor = isActive ? AppTheme.Orange : Color.Transparent;

            foreach (Control c in nb.Controls)
                if (c is Label lbl)
                    lbl.ForeColor = isActive ? Color.White : AppTheme.SidebarText;
        }
        _activeNavBtn = navBtn;
    }

    public void NavigateTo(string key, object? param = null)
    {
        switch (key)
        {
            case "accueil":
                SetActiveNav(_navAccueil);
                _headerTitle.Text = "Accueil";
                LoadView(new AccueilView(this));
                break;

            case "items":                              // ← NEW
                SetActiveNav(_navItems);
                _headerTitle.Text = "Objets trouvés";
                LoadView(new ItemsListView(this));
                break;

            case "reclamations":
                SetActiveNav(_navReclamations);
                _headerTitle.Text = "Réclamations";
                LoadView(new ClaimsListView(this));
                break;

            case "review" when param is int id:
                _headerTitle.Text = $"Examiner la réclamation #{id}";
                LoadView(new ClaimReviewView(this, id));
                break;
        }
    }

    public void UpdatePendingCount(int count)
    {
        // Could update a badge on the nav item if needed
    }

    private void LoadView(UserControl view)
    {
        _currentView?.Dispose();
        _contentHost.Controls.Clear();
        view.Dock = DockStyle.Fill;
        _contentHost.Controls.Add(view);
        _currentView = view;
    }

    private async void OnLogout(object? sender, EventArgs e)
    {
        var result = MessageBox.Show(
            "Voulez-vous vraiment vous déconnecter ?",
            "Déconnexion",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (result != DialogResult.Yes) return;

        await AppState.Api.LogoutAsync();
        AppState.CurrentUser = null;

        var login = new LoginForm();
        login.Show();
        Close();
    }
}
