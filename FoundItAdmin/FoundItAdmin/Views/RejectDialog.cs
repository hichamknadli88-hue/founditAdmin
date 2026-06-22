using System;
using System.Drawing;
using System.Windows.Forms;
using FoundItAdmin.Controls;
using FoundItAdmin.Theme;

namespace FoundItAdmin.Views;

/// <summary>Modal dialog for entering a rejection reason (min 10 chars).</summary>
public class RejectDialog : Form
{
    public string Reason { get; private set; } = "";

    private TextBox _reasonBox   = null!;
    private Label   _errorLabel  = null!;
    private Button  _confirmBtn  = null!;

    private static readonly string[] PresetReasons = new[]
    {
        "La description ne correspond pas Ã  l'objet trouvÃ©.",
        "Les informations fournies sont insuffisantes.",
        "Une autre rÃ©clamation a dÃ©jÃ  Ã©tÃ© approuvÃ©e pour cet objet.",
        "La rÃ©clamation semble frauduleuse ou incomplÃ¨te.",
        "L'objet a dÃ©jÃ  Ã©tÃ© restituÃ© Ã  son propriÃ©taire.",
    };

    public RejectDialog()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        Text            = "Motif de rejet";
        Size            = new Size(500, 440);
        MinimumSize     = new Size(500, 440);        StartPosition   = FormStartPosition.CenterParent;
        BackColor       = AppTheme.Cream;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox     = false;
        MinimizeBox     = false;

        int y = 20;

        // Title
        var title = UiFactory.Heading2("Rejeter la rÃ©clamation");
        title.Location = new Point(24, y);
        Controls.Add(title);
        y += title.PreferredHeight + 8;

        var sub = UiFactory.MutedLabel("SÃ©lectionnez un motif prÃ©dÃ©fini ou saisissez un motif personnalisÃ© (min. 10 caractÃ¨res).");
        sub.MaximumSize = new Size(450, 0);
        sub.Location    = new Point(24, y);
        Controls.Add(sub);
        y += sub.PreferredHeight + 16;

        // Preset reasons
        var presetLabel = UiFactory.Heading3("Motifs prÃ©dÃ©finis");
        presetLabel.Location = new Point(24, y);
        Controls.Add(presetLabel);
        y += 24;

        foreach (var preset in PresetReasons)
        {
            var btn = new Button
            {
                Text      = preset,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = AppTheme.Navy,
                Font      = AppTheme.FontSmall,
                TextAlign = ContentAlignment.MiddleLeft,
                Left      = 24,
                Top       = y,
                Width     = 450,
                Height    = 26,
                Cursor    = Cursors.Hand,
            };
            btn.FlatAppearance.BorderColor = AppTheme.Border;
            btn.FlatAppearance.BorderSize  = 1;
            string capturedPreset = preset;
            btn.Click += (s, e) => _reasonBox.Text = capturedPreset;
            Controls.Add(btn);
            y += 30;
        }

        y += 8;

        // Custom reason
        var customLabel = UiFactory.Heading3("Motif personnalisÃ©");
        customLabel.Location = new Point(24, y);
        Controls.Add(customLabel);
        y += 24;

        _reasonBox = UiFactory.StyledTextBox(multiline: true, height: 70);
        _reasonBox.Left        = 24;
        _reasonBox.Top         = y;
        _reasonBox.Width       = 450;
        _reasonBox.Height      = 70;
        _reasonBox.ScrollBars  = ScrollBars.Vertical;
        Controls.Add(_reasonBox);
        y += 78;

        // Error
        _errorLabel = new Label
        {
            ForeColor = AppTheme.StatusRejected,
            Font      = AppTheme.FontSmall,
            Left      = 24,
            Top       = y,
            Width     = 450,
            Height    = 20,
            Visible   = false,
        };
        Controls.Add(_errorLabel);
        y += 24;

        // Buttons
        _confirmBtn = UiFactory.DangerButton("Confirmer le rejet", 160, 36);
        _confirmBtn.Left  = 24;
        _confirmBtn.Top   = y;
        _confirmBtn.Click += OnConfirm;
        Controls.Add(_confirmBtn);

        var cancelBtn = UiFactory.SecondaryButton("Annuler", 100, 36);
        cancelBtn.Left  = _confirmBtn.Right + 12;
        cancelBtn.Top   = y;
        cancelBtn.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
        Controls.Add(cancelBtn);

        // Adjust form height
        Height = y + 100;
    }

    private void OnConfirm(object? sender, EventArgs e)
    {
        var reason = _reasonBox.Text.Trim();
        if (reason.Length < 10)
        {
            _errorLabel.Text    = "Le motif doit contenir au moins 10 caractÃ¨res.";
            _errorLabel.Visible = true;
            return;
        }
        Reason       = reason;
        DialogResult = DialogResult.OK;
        Close();
    }
}

