using System;
using System.Drawing;
using System.Windows.Forms;
using FoundItAdmin.Controls;
using FoundItAdmin.Forms;
using FoundItAdmin.Theme;

namespace FoundItAdmin.Views;

public class AccueilView : UserControl
{
    private readonly MainShellForm _shell;
    private Label _pendingCountLabel = null!;

    public AccueilView() : this(null!) { }
    public AccueilView(MainShellForm shell)
    {
        _shell = shell;
        BackColor = AppTheme.Cream;
        Padding = new Padding(32);
        InitializeComponent();
        LoadPendingCount();
    }

    private void InitializeComponent()
    {
        var welcome = UiFactory.Heading2($"Bonjour, {AppState.CurrentUser?.Name ?? "Admin"} 👋");
        welcome.Location = new Point(32, 32);
        Controls.Add(welcome);

        var sub = UiFactory.MutedLabel("Voici un aperçu de l'activité en cours.");
        sub.Location = new Point(32, welcome.Bottom + 6);
        Controls.Add(sub);

        // Pending card
        var card = new Panel
        {
            Left      = 32,
            Top       = sub.Bottom + 28,
            Width     = 280,
            Height    = 120,
            BackColor = AppTheme.Navy,
        };
        card.Paint += (s, e) =>
        {
            var g = e.Graphics;
            using var pen = new Pen(AppTheme.Orange, 3);
            g.DrawLine(pen, 0, 0, 0, card.Height);
        };

        var cardTitle = new Label
        {
            Text      = "RÉCLAMATIONS EN ATTENTE",
            Font      = new Font("Segoe UI", 8f, FontStyle.Bold),
            ForeColor = AppTheme.SidebarText,
            AutoSize  = true,
            Location  = new Point(20, 18),
        };

        _pendingCountLabel = new Label
        {
            Text      = "…",
            Font      = new Font("Segoe UI", 32f, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize  = true,
            Location  = new Point(20, 38),
        };

        card.Controls.Add(cardTitle);
        card.Controls.Add(_pendingCountLabel);
        Controls.Add(card);

        // Quick link button
        var btn = UiFactory.PrimaryButton("Voir les réclamations en attente", 260, 38);
        btn.Left = 32;
        btn.Top  = card.Bottom + 20;
        btn.Click += (s, e) => _shell?.NavigateTo("reclamations");
        Controls.Add(btn);
    }

    private async void LoadPendingCount()
    {
        try
        {
            var result = await AppState.Api.GetClaimsAsync(status: "pending", perPage: 1);
            _pendingCountLabel.Text = result.Meta?.PendingCount.ToString() ?? result.Meta?.Total.ToString() ?? "?";
        }
        catch
        {
            _pendingCountLabel.Text = "?";
        }
    }
}
