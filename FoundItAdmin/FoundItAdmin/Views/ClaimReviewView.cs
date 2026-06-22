using System;
using System.Drawing;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;
using FoundItAdmin.Api;
using FoundItAdmin.Controls;
using FoundItAdmin.Forms;
using FoundItAdmin.Models;
using FoundItAdmin.Theme;

namespace FoundItAdmin.Views;

public class ClaimReviewView : UserControl
{
    private readonly MainShellForm _shell;
    private readonly int _claimId;
    private ClaimDto? _claim;

    // Layout panels
    private Panel _loadingPanel = null!;
    private Panel _contentPanel = null!;
    private Panel _errorPanel   = null!;

    // Left panel controls
    private Label  _itemName    = null!;
    private Label  _itemDesc    = null!;
    private Label  _itemMeta    = null!;
    private Panel  _itemStatus  = null!;
    private PictureBox _itemImg = null!;

    // Right panel controls
    private Label  _claimantName  = null!;
    private Label  _claimantEmail = null!;
    private Label  _claimNotes    = null!;
    private Label  _claimStatus   = null!;
    private Label  _claimDate     = null!;
    private Panel  _competingPanel = null!;

    // Action buttons
    private Button _approveBtn = null!;
    private Button _rejectBtn  = null!;
    private Button _backBtn    = null!;

    public ClaimReviewView(MainShellForm shell, int claimId)
    {
        _shell   = shell;
        _claimId = claimId;
        BackColor = AppTheme.Cream;
        InitializeComponent();
        _ = LoadClaimAsync();
    }

    private void InitializeComponent()
    {
        // â”€â”€ Top action bar â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        var actionBar = new Panel
        {
            Height    = 56,
            Dock      = DockStyle.Top,
            BackColor = Color.White,
            Padding   = new Padding(20, 10, 20, 8),
        };
        actionBar.Paint += (s, e) =>
        {
            using var pen = new Pen(AppTheme.Border, 1);
            e.Graphics.DrawLine(pen, 0, actionBar.Height - 1, actionBar.Width, actionBar.Height - 1);
        };

        _backBtn = UiFactory.SecondaryButton("â† Retour", 100, 32);
        _backBtn.Location = new Point(20, 12);
        _backBtn.Click   += (s, e) => _shell.NavigateTo("reclamations");
        actionBar.Controls.Add(_backBtn);

        _approveBtn = UiFactory.PrimaryButton("âœ”  Approuver", 140, 32);
        _approveBtn.Click += (s, e) => _ = OnApproveAsync();
        actionBar.Controls.Add(_approveBtn);

        _rejectBtn = UiFactory.DangerButton("âœ˜  Rejeter", 130, 32);
        _rejectBtn.Click += (s, e) => ShowRejectDialog();
        actionBar.Controls.Add(_rejectBtn);

        actionBar.Layout += (s, e) =>
        {
            _rejectBtn.Left   = actionBar.Width - _rejectBtn.Width - 20;
            _rejectBtn.Top    = 12;
            _approveBtn.Left  = _rejectBtn.Left - _approveBtn.Width - 10;
            _approveBtn.Top   = 12;
        };

        // â”€â”€ Loading overlay â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        _loadingPanel = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.Cream };
        var loadingLbl = UiFactory.LoadingLabel("Chargement de la rÃ©clamationâ€¦");
        _loadingPanel.Controls.Add(loadingLbl);
        _loadingPanel.Layout += (s, e) =>
        {
            loadingLbl.Location = new Point(
                (_loadingPanel.Width  - loadingLbl.Width)  / 2,
                (_loadingPanel.Height - loadingLbl.Height) / 2);
        };

        // â”€â”€ Error panel â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        _errorPanel = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.Cream, Visible = false };
        var errorLbl = new Label
        {
            ForeColor = AppTheme.StatusRejected,
            Font      = AppTheme.FontH3,
            AutoSize  = true,
            Name      = "errorLbl",
        };
        _errorPanel.Controls.Add(errorLbl);
        _errorPanel.Layout += (s, e) =>
        {
            errorLbl.Location = new Point(
                (_errorPanel.Width  - errorLbl.Width)  / 2,
                (_errorPanel.Height - errorLbl.Height) / 2);
        };

        // â”€â”€ Content: two-column layout â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        _contentPanel = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.Cream, Visible = false };

        var splitContainer = new SplitContainer
        {
            Dock             = DockStyle.Fill,
            Orientation      = Orientation.Vertical,
            FixedPanel       = FixedPanel.None,
            BackColor        = AppTheme.Cream,
            BorderStyle      = BorderStyle.None,
            Panel1MinSize    = 100,
            Panel2MinSize    = 100,
            IsSplitterFixed  = false,
        };
        splitContainer.SplitterWidth = 8;
        splitContainer.HandleCreated += (s, e) =>
        {
            int target = Math.Max(splitContainer.Panel1MinSize,
                Math.Min(splitContainer.Width / 2,
                    splitContainer.Width - splitContainer.Panel2MinSize - splitContainer.SplitterWidth));
            if (target > 0 && target < splitContainer.Width)
                splitContainer.SplitterDistance = target;
        };

        // Left: found item
        BuildItemPanel(splitContainer.Panel1);

        // Right: claim details
        BuildClaimPanel(splitContainer.Panel2);

        _contentPanel.Controls.Add(splitContainer);
        splitContainer.SplitterMoved += (s, e) =>
        {
            // Keep at ~50% by default â€” user can drag
        };

        var wrap = new Panel { Dock = DockStyle.Fill };
        wrap.Controls.Add(_contentPanel);
        wrap.Controls.Add(_errorPanel);
        wrap.Controls.Add(_loadingPanel);

        Controls.Add(wrap);
        Controls.Add(actionBar);
    }

    private void BuildItemPanel(SplitterPanel panel)
    {
        panel.BackColor = AppTheme.Cream;
        panel.Padding   = new Padding(20, 20, 10, 20);

        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

        // Header
        var header = new Panel { Height = 36, Dock = DockStyle.Top, BackColor = AppTheme.Navy };
        var headerLabel = new Label
        {
            Text      = "OBJET TROUVÃ‰ â€” DÃ©claration",
            Font      = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            ForeColor = AppTheme.SidebarText,
            AutoSize  = true,
            Location  = new Point(16, 10),
        };
        header.Controls.Add(headerLabel);

        // Image
        _itemImg = new PictureBox
        {
            Height   = 200,
            Dock     = DockStyle.Top,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = AppTheme.Cream,
        };

        // Card body
        var card = UiFactory.Card();
        card.Dock    = DockStyle.Top;
        card.Padding = new Padding(20);
        card.Height  = 340;

        _itemStatus = new Panel { Height = 24, BackColor = Color.Transparent };
        _itemStatus.Location = new Point(20, 16);

        _itemName = new Label
        {
            Font      = AppTheme.FontH2,
            ForeColor = AppTheme.TextDark,
            AutoSize  = false,
            Height    = 32,
            Dock      = DockStyle.Top,
            Padding   = new Padding(0, 8, 0, 0),
        };

        var descLabel = UiFactory.MutedLabel("Description de l'objet trouvÃ©");
        descLabel.Dock = DockStyle.Top;

        _itemDesc = new Label
        {
            Font      = AppTheme.FontBody,
            ForeColor = AppTheme.TextDark,
            AutoSize  = false,
            Dock      = DockStyle.Top,
            Height    = 100,
            Padding   = new Padding(0, 4, 0, 8),
        };

        var metaLabel = UiFactory.MutedLabel("CatÃ©gorie / Lieu / Date de trouvaille");
        metaLabel.Dock = DockStyle.Top;

        _itemMeta = new Label
        {
            Font      = AppTheme.FontBody,
            ForeColor = AppTheme.TextMuted,
            AutoSize  = false,
            Dock      = DockStyle.Top,
            Height    = 50,
        };

        card.Controls.Add(_itemMeta);
        card.Controls.Add(metaLabel);
        card.Controls.Add(UiFactory.HSeparator());
        card.Controls.Add(_itemDesc);
        card.Controls.Add(descLabel);
        card.Controls.Add(UiFactory.HSeparator());
        card.Controls.Add(_itemName);
        card.Controls.Add(_itemStatus);

        scroll.Controls.Add(card);
        scroll.Controls.Add(_itemImg);
        scroll.Controls.Add(header);

        panel.Controls.Add(scroll);
    }

    private void BuildClaimPanel(SplitterPanel panel)
    {
        panel.BackColor = AppTheme.Cream;
        panel.Padding   = new Padding(10, 20, 20, 20);

        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

        // Header
        var header = new Panel { Height = 36, Dock = DockStyle.Top, BackColor = AppTheme.Orange };
        var headerLabel = new Label
        {
            Text      = "RÃ‰CLAMATION â€” Ã€ examiner",
            Font      = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize  = true,
            Location  = new Point(16, 10),
        };
        header.Controls.Add(headerLabel);

        // Main claim card
        var card = UiFactory.Card();
        card.Dock    = DockStyle.Top;
        card.Padding = new Padding(20);
        card.Height  = 260;

        _claimantName = new Label
        {
            Font      = AppTheme.FontH3,
            ForeColor = AppTheme.TextDark,
            AutoSize  = false,
            Dock      = DockStyle.Top,
            Height    = 24,
        };
        _claimantEmail = UiFactory.MutedLabel("");
        _claimantEmail.Dock = DockStyle.Top;

        var notesLabel = UiFactory.MutedLabel("Description de la rÃ©clamation");
        notesLabel.Dock = DockStyle.Top;

        _claimNotes = new Label
        {
            Font      = AppTheme.FontBody,
            ForeColor = AppTheme.TextDark,
            AutoSize  = false,
            Dock      = DockStyle.Top,
            Height    = 100,
            Padding   = new Padding(0, 4, 0, 8),
        };

        var metaRow = new FlowLayoutPanel
        {
            Dock            = DockStyle.Top,
            Height          = 32,
            FlowDirection   = FlowDirection.LeftToRight,
            WrapContents    = false,
        };
        _claimStatus = new Label { Font = AppTheme.FontBadge, AutoSize = true, Padding = new Padding(0, 6, 0, 0) };
        _claimDate   = new Label { Font = AppTheme.FontSmall, ForeColor = AppTheme.TextMuted, AutoSize = true, Padding = new Padding(12, 6, 0, 0) };
        metaRow.Controls.Add(_claimStatus);
        metaRow.Controls.Add(_claimDate);

        card.Controls.Add(_claimNotes);
        card.Controls.Add(notesLabel);
        card.Controls.Add(UiFactory.HSeparator());
        card.Controls.Add(metaRow);
        card.Controls.Add(UiFactory.HSeparator());
        card.Controls.Add(_claimantEmail);
        card.Controls.Add(_claimantName);

        // Competing claims section
        _competingPanel = new Panel
        {
            Dock      = DockStyle.Top,
            Height    = 0,
            BackColor = AppTheme.Cream,
        };

        scroll.Controls.Add(_competingPanel);
        scroll.Controls.Add(card);
        scroll.Controls.Add(header);

        panel.Controls.Add(scroll);
    }

    private async Task LoadClaimAsync()
    {
        _loadingPanel.Visible = true;
        _contentPanel.Visible = false;
        _errorPanel.Visible   = false;

        try
        {
            _claim = await AppState.Api.GetClaimAsync(_claimId);
            PopulateUi();
            _loadingPanel.Visible = false;
            _contentPanel.Visible = true;

            // Disable actions for non-pending claims
            bool isPending = _claim.Status == "pending";
            _approveBtn.Enabled = isPending;
            _rejectBtn.Enabled  = isPending;
            if (!isPending)
            {
                _approveBtn.Text = "Approuver (dÃ©jÃ  traitÃ©)";
                _rejectBtn.Text  = "Rejeter (dÃ©jÃ  traitÃ©)";
            }
        }
        catch (ApiException ex)
        {
            ShowError(ex.GetUserMessage());
        }
        catch (Exception ex)
        {
            ShowError($"Impossible de charger la rÃ©clamation : {ex.Message}");
        }
    }

    private void PopulateUi()
    {
        if (_claim == null) return;

        // Item panel
        var item = _claim.Item;
        if (item != null)
        {
            _itemName.Text = item.Name;
            _itemDesc.Text = item.Description;
            _itemMeta.Text = $"{item.Category ?? "â€”"}  Â·  {item.Location ?? "â€”"}  Â·  {item.FoundDate ?? "â€”"}";

            // Clear status badge area
            _itemStatus.Controls.Clear();
            var badge = UiFactory.StatusBadge(item.Status);
            badge.Location = new Point(0, 0);
            _itemStatus.Controls.Add(badge);

            // Load image
            if (!string.IsNullOrEmpty(item.ImageUrl))
            {
                _ = LoadImageAsync(item.ImageUrl);
            }
            else
            {
                _itemImg.Height = 0;
            }
        }

        // Claim panel
        var claimant = _claim.Claimant;
        _claimantName.Text  = claimant?.Name  ?? "RÃ©clamant inconnu";
        _claimantEmail.Text = claimant?.Email ?? "";
        _claimNotes.Text    = _claim.ClaimNotes;
        _claimStatus.Text   = AppTheme.StatusLabel(_claim.Status);
        _claimStatus.ForeColor = AppTheme.StatusColor(_claim.Status);
        _claimDate.Text     = $"Soumis le {_claim.CreatedAt:dd/MM/yyyy Ã  HH:mm}";

        // Competing claims
        BuildCompetingClaims();
    }

    private void BuildCompetingClaims()
    {
        _competingPanel.Controls.Clear();
        var others = _claim?.CompetingClaims;
        if (others == null || others.Count == 0)
        {
            _competingPanel.Height = 0;
            return;
        }

        int y = 0;

        var title = UiFactory.Heading3($"Autres rÃ©clamations sur cet objet ({others.Count})");
        title.Location = new Point(0, y);
        _competingPanel.Controls.Add(title);
        y += 28;

        foreach (var c in others)
        {
            var row = new Panel
            {
                Left      = 0,
                Top       = y,
                Width     = _competingPanel.Width,
                Height    = 44,
                BackColor = Color.White,
                Anchor    = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
                Padding   = new Padding(12, 8, 12, 0),
            };
            row.Paint += (s, e) =>
            {
                using var pen = new Pen(AppTheme.Border, 1);
                e.Graphics.DrawRectangle(pen, 0, 0, row.Width - 1, row.Height - 1);
            };

            var nameL = new Label
            {
                Text      = c.Claimant?.Name ?? "â€”",
                Font      = AppTheme.FontH3,
                ForeColor = AppTheme.TextDark,
                AutoSize  = true,
                Location  = new Point(12, 10),
            };
            var statusL = new Label
            {
                Text      = AppTheme.StatusLabel(c.Status),
                Font      = AppTheme.FontSmall,
                ForeColor = AppTheme.StatusColor(c.Status),
                AutoSize  = true,
                Location  = new Point(12, 28),
            };
            var dateL = new Label
            {
                Text      = c.CreatedAt.ToString("dd/MM/yyyy"),
                Font      = AppTheme.FontSmall,
                ForeColor = AppTheme.TextMuted,
                AutoSize  = true,
            };

            row.Controls.Add(nameL);
            row.Controls.Add(statusL);
            row.Controls.Add(dateL);
            row.Layout += (s, e) =>
            {
                dateL.Top  = 16;
                dateL.Left = row.Width - dateL.Width - 12;
            };

            _competingPanel.Controls.Add(row);
            y += 52;
        }

        _competingPanel.Height = y + 8;
    }

    private async Task LoadImageAsync(string url)
    {
        try
        {
            using var client = new HttpClient();
            var bytes = await client.GetByteArrayAsync(url);
            using var ms = new System.IO.MemoryStream(bytes);
            var img = Image.FromStream(ms);
            if (!IsDisposed)
            {
                _itemImg.Image  = img;
                _itemImg.Height = 200;
            }
        }
        catch
        {
            _itemImg.Height = 0;
        }
    }

    private async Task OnApproveAsync()
    {
        var confirm = MessageBox.Show(
            $"Approuver la rÃ©clamation #{_claimId} ?\n\nCette action notifiera le rÃ©clamant.",
            "Confirmer l'approbation",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2);

        if (confirm != DialogResult.Yes) return;

        _approveBtn.Enabled = false;
        _approveBtn.Text    = "Traitementâ€¦";

        try
        {
            await AppState.Api.ApproveClaimAsync(_claimId);
            MessageBox.Show(
                "La rÃ©clamation a Ã©tÃ© approuvÃ©e avec succÃ¨s.",
                "ApprouvÃ©e",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            _shell.NavigateTo("reclamations");
        }
        catch (ApiException ex)
        {
            MessageBox.Show(ex.GetUserMessage(), "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _approveBtn.Enabled = true;
            _approveBtn.Text    = "âœ”  Approuver";
        }
    }

    private void ShowRejectDialog()
    {
        using var dialog = new RejectDialog();
        if (dialog.ShowDialog() == DialogResult.OK)
        {
            _ = OnRejectAsync(dialog.Reason);
        }
    }

    private async Task OnRejectAsync(string reason)
    {
        _rejectBtn.Enabled = false;
        _rejectBtn.Text    = "Traitementâ€¦";

        try
        {
            await AppState.Api.RejectClaimAsync(_claimId, reason);
            MessageBox.Show(
                "La rÃ©clamation a Ã©tÃ© rejetÃ©e.",
                "RejetÃ©e",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            _shell.NavigateTo("reclamations");
        }
        catch (ApiException ex)
        {
            MessageBox.Show(ex.GetUserMessage(), "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _rejectBtn.Enabled = true;
            _rejectBtn.Text    = "âœ˜  Rejeter";
        }
    }

    private void ShowError(string msg)
    {
        _loadingPanel.Visible = false;
        _contentPanel.Visible = false;
        _errorPanel.Visible   = true;

        var lbl = _errorPanel.Controls.Find("errorLbl", false);
        if (lbl.Length > 0) ((Label)lbl[0]).Text = msg;
    }
}

