using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using FoundItAdmin.Api;
using FoundItAdmin.Controls;
using FoundItAdmin.Forms;
using FoundItAdmin.Models;
using FoundItAdmin.Theme;

namespace FoundItAdmin.Views;

public class ClaimsListView : UserControl
{
    private readonly MainShellForm _shell;

    // Toolbar
    private TextBox  _searchBox   = null!;
    private ComboBox _statusCombo = null!;
    private ComboBox _sortCombo   = null!;
    private Button   _searchBtn   = null!;

    // Table
    private DataGridView _grid    = null!;
    private Label        _loading = null!;
    private Label        _error   = null!;

    // Pagination
    private Label  _pageLabel   = null!;
    private Button _prevBtn     = null!;
    private Button _nextBtn     = null!;
    private Label  _pendingBadge = null!;

    // State
    private int _currentPage  = 1;
    private int _lastPage     = 1;
    private int _pendingCount = 0;

    public ClaimsListView(MainShellForm shell)
    {
        _shell = shell;
        BackColor = AppTheme.Cream;
        Padding   = new Padding(0);
        InitializeComponent();
        _ = LoadClaimsAsync();
    }

    private void InitializeComponent()
    {
        // ── Toolbar ────────────────────────────────────────────────────────────
        var toolbar = new Panel
        {
            Height    = 60,
            Dock      = DockStyle.Top,
            BackColor = Color.White,
            Padding   = new Padding(20, 12, 20, 8),
        };
        toolbar.Paint += (s, e) =>
        {
            using var pen = new Pen(AppTheme.Border, 1);
            e.Graphics.DrawLine(pen, 0, toolbar.Height - 1, toolbar.Width, toolbar.Height - 1);
        };

        _searchBox = UiFactory.StyledTextBox();
        _searchBox.Width       = 240;
        _searchBox.Location    = new Point(20, 16);
        _searchBox.PlaceholderText = "Rechercher…";
        _searchBox.KeyDown    += (s, e) => { if (e.KeyCode == Keys.Enter) ResetAndLoad(); };
        toolbar.Controls.Add(_searchBox);

        _statusCombo = UiFactory.StyledComboBox(130);
        _statusCombo.Location = new Point(_searchBox.Right + 12, 16);
        _statusCombo.Items.AddRange(new object[] { "Tous les statuts", "En attente", "Approuvé", "Rejeté" });
        _statusCombo.SelectedIndex = 1; // default: pending
        _statusCombo.SelectedIndexChanged += (s, e) => ResetAndLoad();
        toolbar.Controls.Add(_statusCombo);

        _sortCombo = UiFactory.StyledComboBox(130);
        _sortCombo.Location = new Point(_statusCombo.Right + 12, 16);
        _sortCombo.Items.AddRange(new object[] { "Plus récent", "Plus ancien" });
        _sortCombo.SelectedIndex = 0;
        _sortCombo.SelectedIndexChanged += (s, e) => ResetAndLoad();
        toolbar.Controls.Add(_sortCombo);

        _searchBtn = UiFactory.PrimaryButton("Rechercher", 100, 28);
        _searchBtn.Location = new Point(_sortCombo.Right + 12, 16);
        _searchBtn.Click   += (s, e) => ResetAndLoad();
        toolbar.Controls.Add(_searchBtn);

        // Pending badge (right side of toolbar)
        _pendingBadge = new Label
        {
            Font      = AppTheme.FontBadge,
            ForeColor = Color.White,
            BackColor = AppTheme.Orange,
            AutoSize  = true,
            Padding   = new Padding(8, 3, 8, 3),
            Visible   = false,
        };
        toolbar.Controls.Add(_pendingBadge);
        toolbar.Layout += (s, e) =>
        {
            _pendingBadge.Top   = (toolbar.Height - _pendingBadge.Height) / 2;
            _pendingBadge.Left  = toolbar.Width - _pendingBadge.Width - 20;
        };

        // ── Grid ───────────────────────────────────────────────────────────────
        _grid = new DataGridView
        {
            Dock                  = DockStyle.Fill,
            BackgroundColor       = AppTheme.Cream,
            BorderStyle           = BorderStyle.None,
            RowHeadersVisible     = false,
            AllowUserToAddRows    = false,
            AllowUserToDeleteRows = false,
            ReadOnly              = true,
            SelectionMode         = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect           = false,
            AutoSizeColumnsMode   = DataGridViewAutoSizeColumnsMode.Fill,
            Font                  = AppTheme.FontBody,
            GridColor             = AppTheme.Border,
            ColumnHeadersHeight   = 36,
            RowTemplate           = { Height = 42 },
            CellBorderStyle       = DataGridViewCellBorderStyle.SingleHorizontal,
        };
        _grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = AppTheme.Navy,
            ForeColor = Color.White,
            Font      = new Font("Segoe UI", 9f, FontStyle.Bold),
            Alignment = DataGridViewContentAlignment.MiddleLeft,
            Padding   = new Padding(8, 0, 0, 0),
        };
        _grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.White,
            ForeColor = AppTheme.TextDark,
            SelectionBackColor = ColorTranslator.FromHtml("#e8f0fe"),
            SelectionForeColor = AppTheme.TextDark,
            Padding = new Padding(8, 0, 0, 0),
        };
        _grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = AppTheme.Cream,
        };

        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colId",       HeaderText = "ID",        FillWeight = 5  });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colItem",      HeaderText = "Objet",     FillWeight = 30 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colClaimant",  HeaderText = "Réclamant", FillWeight = 20 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colStatus",    HeaderText = "Statut",    FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colDate",      HeaderText = "Date",      FillWeight = 15 });
        _grid.Columns.Add(new DataGridViewButtonColumn  { Name = "colAction",    HeaderText = "",          FillWeight = 10, Text = "Examiner", UseColumnTextForButtonValue = true });

        _grid.CellFormatting      += OnCellFormatting;
        _grid.CellDoubleClick     += (s, e) => OpenReview(e.RowIndex);
        _grid.CellClick           += (s, e) => { if (e.ColumnIndex == _grid.Columns["colAction"]?.Index && e.RowIndex >= 0) OpenReview(e.RowIndex); };

        // ── Footer (pagination) ────────────────────────────────────────────────
        var footer = new Panel
        {
            Height    = 48,
            Dock      = DockStyle.Bottom,
            BackColor = Color.White,
            Padding   = new Padding(16, 10, 16, 8),
        };
        footer.Paint += (s, e) =>
        {
            using var pen = new Pen(AppTheme.Border, 1);
            e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
        };

        _prevBtn = UiFactory.SecondaryButton("◀ Précédent", 110, 28);
        _prevBtn.Location = new Point(16, 10);
        _prevBtn.Click   += (s, e) => { _currentPage--; _ = LoadClaimsAsync(); };
        footer.Controls.Add(_prevBtn);

        _pageLabel = UiFactory.BodyLabel("Page 1 / 1");
        footer.Controls.Add(_pageLabel);

        _nextBtn = UiFactory.SecondaryButton("Suivant ▶", 110, 28);
        _nextBtn.Click += (s, e) => { _currentPage++; _ = LoadClaimsAsync(); };
        footer.Controls.Add(_nextBtn);

        footer.Layout += (s, e) =>
        {
            _pageLabel.Top  = (footer.Height - _pageLabel.Height) / 2;
            _pageLabel.Left = (footer.Width - _pageLabel.Width) / 2;
            _nextBtn.Left   = footer.Width - _nextBtn.Width - 16;
            _nextBtn.Top    = 10;
        };

        // ── Loading / error overlays ───────────────────────────────────────────
        _loading = UiFactory.LoadingLabel();
        _error   = new Label
        {
            ForeColor = AppTheme.StatusRejected,
            Font      = AppTheme.FontBody,
            AutoSize  = true,
            Visible   = false,
        };

        var center = new Panel { Dock = DockStyle.Fill };
        center.Controls.Add(_grid);
        center.Controls.Add(_loading);
        center.Controls.Add(_error);
        center.Layout += (s, e) =>
        {
            _loading.Location = new Point((center.Width - _loading.Width) / 2, (center.Height - _loading.Height) / 2);
            _error.Location   = new Point((center.Width - _error.Width) / 2, (center.Height - _error.Height) / 2);
        };

        Controls.Add(center);
        Controls.Add(footer);
        Controls.Add(toolbar);
    }

    private void ResetAndLoad()
    {
        _currentPage = 1;
        _ = LoadClaimsAsync();
    }

    private async Task LoadClaimsAsync()
    {
        SetLoading(true);
        try
        {
            string? status = _statusCombo.SelectedIndex switch
            {
                1 => "pending",
                2 => "approved",
                3 => "rejected",
                _ => null,
            };
            string sort  = _sortCombo.SelectedIndex == 1 ? "oldest" : "newest";
            string search = _searchBox.Text.Trim();

            var data = await AppState.Api.GetClaimsAsync(status, search, sort, _currentPage);

            _grid.Rows.Clear();
            foreach (var claim in data.Data)
            {
                _grid.Rows.Add(
                    $"#{claim.Id}",
                    claim.Item?.Name ?? "—",
                    claim.Claimant?.Name ?? "—",
                    AppTheme.StatusLabel(claim.Status),
                    claim.CreatedAt.ToString("dd/MM/yyyy"),
                    "Examiner"
                );
                _grid.Rows[_grid.Rows.Count - 1].Tag = claim;
            }

            // Pagination
            _lastPage = data.Meta?.LastPage ?? 1;
            _pendingCount = data.Meta?.PendingCount ?? 0;
            _pageLabel.Text = $"Page {_currentPage} / {_lastPage}  ({data.Meta?.Total ?? 0} total)";
            _prevBtn.Enabled = _currentPage > 1;
            _nextBtn.Enabled = _currentPage < _lastPage;

            // Pending badge
            if (_pendingCount > 0)
            {
                _pendingBadge.Text    = $"{_pendingCount} en attente";
                _pendingBadge.Visible = true;
            }
            else
            {
                _pendingBadge.Visible = false;
            }

            _shell.UpdatePendingCount(_pendingCount);
            _error.Visible = false;
        }
        catch (ApiException ex)
        {
            _error.Text    = ex.StatusCode == 401
                ? "Session expirée. Veuillez vous reconnecter."
                : ex.GetUserMessage();
            _error.Visible = true;
        }
        catch (Exception ex)
        {
            _error.Text    = $"Impossible de charger les réclamations : {ex.Message}";
            _error.Visible = true;
        }
        finally
        {
            SetLoading(false);
        }
    }

    private void SetLoading(bool on)
    {
        _loading.Visible = on;
        _grid.Visible    = !on;
    }

    private void OnCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _grid.Rows.Count) return;
        var row = _grid.Rows[e.RowIndex];
        if (row.Tag is not ClaimDto claim) return;

        // Color the status cell
        if (_grid.Columns[e.ColumnIndex]?.Name == "colStatus")
        {
            e.CellStyle.ForeColor   = AppTheme.StatusColor(claim.Status);
            e.CellStyle.Font        = new Font("Segoe UI", 9f, FontStyle.Bold);
            e.FormattingApplied     = true;
        }

        // Style the action button
        if (_grid.Columns[e.ColumnIndex]?.Name == "colAction")
        {
            e.CellStyle.BackColor  = AppTheme.Navy;
            e.CellStyle.ForeColor  = Color.White;
            e.CellStyle.Font       = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            e.FormattingApplied    = true;
        }
    }

    private void OpenReview(int rowIndex)
    {
        if (rowIndex < 0 || rowIndex >= _grid.Rows.Count) return;
        if (_grid.Rows[rowIndex].Tag is ClaimDto claim)
            _shell.NavigateTo("review", claim.Id);
    }
}
