using System;
using System.Drawing;
using System.Windows.Forms;
using FoundItAdmin.Api;
using FoundItAdmin.Controls;
using FoundItAdmin.Theme;

namespace FoundItAdmin.Forms;

public class LoginForm : Form
{
    private TextBox _urlBox     = null!;
    private TextBox _emailBox   = null!;
    private TextBox _passBox    = null!;
    private Button  _loginBtn   = null!;
    private Label   _errorLabel = null!;

    public LoginForm()
    {
        AppState.LoadSettings();
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        Text            = "FoundIt Admin — Connexion";
        Size            = new Size(440, 580);
        MinimumSize     = new Size(440, 580);
        MaximumSize     = new Size(440, 580);
        StartPosition   = FormStartPosition.CenterScreen;
        BackColor       = AppTheme.Cream;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox     = false;

        // ── Logo / title area ─────────────────────────────────────────────────
        var top = new Panel
        {
            BackColor = AppTheme.Navy,
            Dock = DockStyle.Top,
            Height = 140,
        };

        var logoText = new Label
        {
            Text      = "FoundIt",
            Font      = new Font("Segoe UI", 28f, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize  = true,
        };
        var tagline = new Label
        {
            Text      = "Administration",
            Font      = new Font("Segoe UI", 11f),
            ForeColor = AppTheme.SidebarText,
            AutoSize  = true,
        };
        var dot = new Panel { BackColor = AppTheme.Orange, Size = new Size(8, 8) };

        top.Paint += (s, e) => { };
        top.Controls.Add(logoText);
        top.Controls.Add(tagline);
        top.Controls.Add(dot);

        top.Layout += (s, e) =>
        {
            logoText.Location = new Point((top.Width - logoText.Width) / 2, 30);
            tagline.Location  = new Point((top.Width - tagline.Width) / 2, logoText.Bottom + 4);
            dot.Location      = new Point(tagline.Left - 14, tagline.Top + 4);
        };

        // ── Form card ─────────────────────────────────────────────────────────
        var card = new Panel
        {
            BackColor = Color.White,
            Padding   = new Padding(32),
            Left      = 24,
            Top       = 160,
            Width     = ClientSize.Width - 48,
            Height    = 360,
            Anchor    = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
        };
        card.Paint += (s, e) =>
        {
            using var pen = new Pen(AppTheme.Border, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };

        int y = 20;

        // URL
        var urlLabel = UiFactory.MutedLabel("URL de l'API");
        urlLabel.Location = new Point(32, y);
        card.Controls.Add(urlLabel);
        y += 20;
        _urlBox = UiFactory.StyledTextBox();
        _urlBox.Text   = AppState.ApiBaseUrl;
        _urlBox.Left   = 32;
        _urlBox.Top    = y;
        _urlBox.Width  = card.Width - 64;
        _urlBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        card.Controls.Add(_urlBox);
        y += 38;

        // Email
        var emailLabel = UiFactory.MutedLabel("Adresse e-mail");
        emailLabel.Location = new Point(32, y);
        card.Controls.Add(emailLabel);
        y += 20;
        _emailBox = UiFactory.StyledTextBox();
        _emailBox.Left   = 32;
        _emailBox.Top    = y;
        _emailBox.Width  = card.Width - 64;
        _emailBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        card.Controls.Add(_emailBox);
        y += 38;

        // Password
        var passLabel = UiFactory.MutedLabel("Mot de passe");
        passLabel.Location = new Point(32, y);
        card.Controls.Add(passLabel);
        y += 20;
        _passBox = UiFactory.StyledTextBox();
        _passBox.Left        = 32;
        _passBox.Top         = y;
        _passBox.Width       = card.Width - 64;
        _passBox.Anchor      = AnchorStyles.Left | AnchorStyles.Right;
        _passBox.PasswordChar = '●';
        _passBox.KeyDown     += (s, e) => { if (e.KeyCode == Keys.Enter) OnLogin(); };
        card.Controls.Add(_passBox);
        y += 44;

        // Error label
        _errorLabel = new Label
        {
            ForeColor = AppTheme.StatusRejected,
            Font      = AppTheme.FontSmall,
            Left      = 32,
            Top       = y,
            Width     = card.Width - 64,
            AutoSize  = false,
            Height    = 36,
            Visible   = false,
        };
        card.Controls.Add(_errorLabel);
        y += 40;

        // Login button
        _loginBtn       = UiFactory.PrimaryButton("Se connecter", card.Width - 64, 40);
        _loginBtn.Left  = 32;
        _loginBtn.Top   = y;
        _loginBtn.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        _loginBtn.Click += (s, e) => OnLogin();
        card.Controls.Add(_loginBtn);

        Controls.Add(top);
        Controls.Add(card);
    }

    private async void OnLogin()
    {
        _errorLabel.Visible = false;
        string url   = _urlBox.Text.Trim();
        string email = _emailBox.Text.Trim();
        string pass  = _passBox.Text;

        if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(pass))
        {
            ShowError("Veuillez remplir tous les champs.");
            return;
        }

        _loginBtn.Enabled = false;
        _loginBtn.Text    = "Connexion…";

        try
        {
            AppState.ApiBaseUrl = url;
            AppState.Api.SetBaseUrl(url);
            AppState.SaveSettings();

            var resp = await AppState.Api.LoginAsync(email, pass);

            if (!resp.User.IsAdmin && resp.User.Role != "admin")
            {
                ShowError("Accès refusé : ce compte n'est pas administrateur.");
                return;
            }

            AppState.CurrentUser = resp.User;
            AppState.Api.SetToken(resp.Token);

            var shell = new MainShellForm();
            shell.Show();
            Hide();
        }
        catch (ApiException ex)
        {
            ShowError(ex.StatusCode == 401
                ? "Email ou mot de passe incorrect."
                : ex.GetUserMessage());
        }
        catch (Exception ex)
        {
            ShowError($"Impossible de joindre le serveur.\n{ex.Message}");
        }
        finally
        {
            _loginBtn.Enabled = true;
            _loginBtn.Text    = "Se connecter";
        }
    }

    private void ShowError(string msg)
    {
        _errorLabel.Text    = msg;
        _errorLabel.Visible = true;
    }
}
