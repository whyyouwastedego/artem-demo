using System;
using System.Drawing;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    internal sealed class TaxLoginForm : Form
    {
        private const int PieceSize = 100;
        private const int CueBannerMessage = 0x1501;
        private readonly TextBox login = new TextBox();
        private readonly TextBox password = new TextBox();
        private readonly Panel puzzlePanel = new Panel();
        private readonly Panel emptySlot = new Panel();
        private readonly PictureBox movingPiece = new PictureBox();
        private readonly TrackBar slider = new TrackBar();
        private readonly Button checkCaptcha = new Button();
        private bool captchaPassed;
        private int pieceStartX;
        private int pieceTargetX;

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        internal TaxLoginForm()
        {
            Text = string.Empty;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(560, 485);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            BackColor = Color.FromArgb(247, 248, 250);

            puzzlePanel.SetBounds(120, 35, 202, 202);
            puzzlePanel.BorderStyle = BorderStyle.FixedSingle;
            puzzlePanel.BackColor = Color.White;
            Controls.Add(puzzlePanel);

            emptySlot.SetBounds(PieceSize, PieceSize, PieceSize, PieceSize);
            emptySlot.BackColor = Color.FromArgb(225, 228, 232);
            emptySlot.BorderStyle = BorderStyle.FixedSingle;
            puzzlePanel.Controls.Add(emptySlot);

            BuildPuzzleImage();

            pieceStartX = puzzlePanel.Right + 8;
            pieceTargetX = puzzlePanel.Left + PieceSize;
            movingPiece.SetBounds(pieceStartX, puzzlePanel.Top + PieceSize, PieceSize, PieceSize);
            movingPiece.SizeMode = PictureBoxSizeMode.Zoom;
            movingPiece.BorderStyle = BorderStyle.FixedSingle;
            movingPiece.Cursor = Cursors.Hand;
            Controls.Add(movingPiece);
            movingPiece.BringToFront();

            slider.SetBounds(105, 255, 350, 42);
            slider.Minimum = 0;
            slider.Maximum = pieceStartX - pieceTargetX;
            slider.TickStyle = TickStyle.None;
            slider.ValueChanged += (s, e) =>
            {
                if (!captchaPassed && movingPiece.Parent == this)
                    movingPiece.Left = pieceStartX - slider.Value;
            };

            checkCaptcha.Text = "Проверить";
            checkCaptcha.SetBounds(205, 310, 150, 38);
            checkCaptcha.FlatStyle = FlatStyle.Flat;
            checkCaptcha.FlatAppearance.BorderSize = 0;
            checkCaptcha.BackColor = Color.FromArgb(220, 231, 239);
            checkCaptcha.ForeColor = Color.FromArgb(35, 39, 47);
            checkCaptcha.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            checkCaptcha.Click += CheckCaptchaClick;

            StyleInput(login);
            StyleInput(password);
            login.SetBounds(30, 370, 240, 35);
            password.SetBounds(290, 370, 240, 35);
            password.UseSystemPasswordChar = true;

            var submit = new Button
            {
                Text = "Войти",
                Bounds = new Rectangle(205, 425, 150, 40),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(35, 39, 47),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            submit.FlatAppearance.BorderSize = 0;
            submit.Click += LoginClick;

            var databaseSettings = new Button
            {
                Text = "Подключение к БД",
                Bounds = new Rectangle(390, 8, 160, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(232, 236, 240),
                ForeColor = Color.FromArgb(35, 39, 47),
                Font = new Font("Segoe UI", 8, FontStyle.Regular),
                Cursor = Cursors.Hand
            };
            databaseSettings.FlatAppearance.BorderSize = 0;
            databaseSettings.Click += (s, e) =>
            {
                using (var settings = new DatabaseConnectionForm())
                    settings.ShowDialog(this);
            };

            Controls.AddRange(new Control[] { slider, checkCaptcha, login, password, submit, databaseSettings });
            SendMessage(login.Handle, CueBannerMessage, IntPtr.Zero, "Логин");
            SendMessage(password.Handle, CueBannerMessage, IntPtr.Zero, "Пароль");
            AcceptButton = submit;
        }

        private static void StyleInput(TextBox input)
        {
            input.BorderStyle = BorderStyle.FixedSingle;
            input.Font = new Font("Segoe UI", 10);
            input.BackColor = Color.White;
            input.ForeColor = Color.FromArgb(35, 39, 47);
        }

        private void BuildPuzzleImage()
        {
            string imagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "captcha_champion.jpg");
            if (!File.Exists(imagePath))
                throw new FileNotFoundException("Не найден файл captcha_champion.jpg рядом с приложением.", imagePath);

            using (var original = Image.FromFile(imagePath))
            using (var square = new Bitmap(PieceSize * 2, PieceSize * 2))
            {
                using (var g = Graphics.FromImage(square))
                {
                    g.Clear(Color.White);
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    float scale = Math.Max((PieceSize * 2f) / original.Width, (PieceSize * 2f) / original.Height);
                    int scaledWidth = (int)Math.Ceiling(original.Width * scale);
                    int scaledHeight = (int)Math.Ceiling(original.Height * scale);
                    int offsetX = (PieceSize * 2 - scaledWidth) / 2;
                    int offsetY = (PieceSize * 2 - scaledHeight) / 2;
                    g.DrawImage(original, new Rectangle(offsetX, offsetY, scaledWidth, scaledHeight));
                }

                AddFixedPiece(square, new Rectangle(0, 0, PieceSize, PieceSize), new Point(0, 0));
                AddFixedPiece(square, new Rectangle(PieceSize, 0, PieceSize, PieceSize), new Point(PieceSize, 0));
                AddFixedPiece(square, new Rectangle(0, PieceSize, PieceSize, PieceSize), new Point(0, PieceSize));

                var lastFragment = new Bitmap(PieceSize, PieceSize);
                using (var g = Graphics.FromImage(lastFragment))
                {
                    g.DrawImage(square, new Rectangle(0, 0, PieceSize, PieceSize),
                        new Rectangle(PieceSize, PieceSize, PieceSize, PieceSize), GraphicsUnit.Pixel);
                }
                movingPiece.Image = lastFragment;
            }
        }

        private void AddFixedPiece(Bitmap source, Rectangle sourceRect, Point location)
        {
            var fragment = new Bitmap(PieceSize, PieceSize);
            using (var g = Graphics.FromImage(fragment))
            {
                g.DrawImage(source, new Rectangle(0, 0, PieceSize, PieceSize), sourceRect, GraphicsUnit.Pixel);
            }

            var picture = new PictureBox
            {
                Image = fragment,
                Location = location,
                Size = new Size(PieceSize, PieceSize),
                SizeMode = PictureBoxSizeMode.Zoom,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White
            };
            puzzlePanel.Controls.Add(picture);
            picture.BringToFront();
        }

        private void CheckCaptchaClick(object sender, EventArgs e)
        {
            if (captchaPassed) return;

            if (Math.Abs(movingPiece.Left - pieceTargetX) > 4)
            {
                if (String.IsNullOrWhiteSpace(login.Text))
                {
                    MessageBox.Show("Сначала введи логин, чтобы попытка была привязана к аккаунту.",
                        "CAPTCHA", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    login.Focus();
                    return;
                }

                try
                {
                    string result = TaxDatabase.RegisterFailedCaptchaAttempt(login.Text.Trim());
                    MessageBox.Show(result, "CAPTCHA", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось записать попытку: " + ex.Message,
                        "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }

            captchaPassed = true;
            movingPiece.Parent = puzzlePanel;
            movingPiece.Location = new Point(PieceSize, PieceSize);
            movingPiece.BringToFront();
            slider.Enabled = false;
            emptySlot.Visible = false;
        }

        private void LoginClick(object sender, EventArgs e)
        {
            if (!captchaPassed)
            {
                MessageBox.Show("Сначала соберите капчу.", "Вход", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (String.IsNullOrWhiteSpace(login.Text) || String.IsNullOrEmpty(password.Text))
            {
                MessageBox.Show("Введите логин и пароль.", "Вход", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string result;
                if (!TaxDatabase.Authenticate(login.Text.Trim(), password.Text, out result))
                {
                    MessageBox.Show(result, "Вход", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                Hide();
                using (var menu = new MainMenuForm(result))
                    menu.ShowDialog(this);
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось подключиться к базе данных. Проверьте SQL Server и строку подключения.\r\n" + ex.Message,
                    "Ошибка подключения", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (movingPiece.Image != null) movingPiece.Image.Dispose();
                foreach (Control control in puzzlePanel.Controls)
                {
                    var picture = control as PictureBox;
                    if (picture != null && picture.Image != null) picture.Image.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class DatabaseConnectionForm : Form
    {
        private readonly TextBox server = new TextBox();

        internal DatabaseConnectionForm()
        {
            Text = "Настройка подключения к SQL Server";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(460, 190);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            Controls.Add(new Label
            {
                Text = "Имя сервера / экземпляра SQL Server:",
                AutoSize = true,
                Location = new Point(20, 20)
            });

            server.SetBounds(20, 48, 420, 30);
            server.Font = new Font("Segoe UI", 10);
            server.Text = TaxDatabase.CurrentServer;
            Controls.Add(server);

            Controls.Add(new Label
            {
                Text = "Примеры: .  |  .\\SQLEXPRESS  |  (localdb)\\MSSQLLocalDB  |  ИМЯ-ПК\\SQLEXPRESS",
                AutoSize = true,
                Location = new Point(20, 86),
                ForeColor = Color.DimGray
            });

            var testAndSave = new Button
            {
                Text = "Проверить и сохранить",
                Bounds = new Rectangle(20, 125, 190, 38),
                BackColor = Color.FromArgb(35, 39, 47),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            testAndSave.FlatAppearance.BorderSize = 0;
            testAndSave.Click += TestAndSave;
            Controls.Add(testAndSave);

            var cancel = new Button
            {
                Text = "Закрыть",
                Bounds = new Rectangle(225, 125, 100, 38),
                DialogResult = DialogResult.Cancel
            };
            Controls.Add(cancel);
            CancelButton = cancel;
        }

        private void TestAndSave(object sender, EventArgs e)
        {
            string value = server.Text.Trim();
            try
            {
                TaxDatabase.TestConnection(value);
                TaxDatabase.SaveServer(value);
                MessageBox.Show("Подключение успешно! Настройки сохранены для текущего пользователя Windows.",
                    "SQL Server", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось подключиться. Проверь имя экземпляра SQL Server и убедись, что база TaxOfficeDB создана.\r\n\r\n" + ex.Message,
                    "Ошибка подключения", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    internal sealed class MainMenuForm : Form
    {
        internal MainMenuForm(string user)
        {
            Text="Главное меню — Налоговая инспекция"; StartPosition=FormStartPosition.CenterParent; ClientSize=new Size(460,390); FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false;
            Controls.Add(new Label { Text="Пользователь: "+user, AutoSize=true, Location=new Point(20,16) });
            var entries = new[] { new[]{"Налогоплательщики","Taxpayers"}, new[]{"Виды налогов","TaxTypes"}, new[]{"Декларации","Declarations"}, new[]{"Платежи","Payments"}, new[]{"Проверки","Inspections"}, new[]{"Заметки","Notes"} };
            int y=48; foreach(var row in entries) { var button=new Button { Text=row[0], Bounds=new Rectangle(20,y,280,36) }; var table=row[1]; button.Click+=(s,e)=>{ using(var form=new TableEditorForm(table,row[0])) form.ShowDialog(this); }; Controls.Add(button); y+=43; }
            var accounts=new Button { Text="Учетные записи", Bounds=new Rectangle(320,48,120,36) }; accounts.Click+=(s,e)=>{ using(var form=new AccountsForm()) form.ShowDialog(this); }; Controls.Add(accounts);
        }
    }

    internal sealed class TableEditorForm : Form
    {
        private readonly string table;
        private readonly DataGridView grid = new DataGridView();
        private DataTable data;
        private SqlDataAdapter adapter;
        internal TableEditorForm(string tableName, string caption)
        {
            table=tableName; Text=caption; StartPosition=FormStartPosition.CenterParent; Width=1000; Height=620;
            grid.Dock=DockStyle.Fill; grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.DisplayedCells; grid.AllowUserToAddRows=true; grid.AllowUserToDeleteRows=true;
            var bar=new FlowLayoutPanel { Dock=DockStyle.Top, Height=42, Padding=new Padding(6) };
            var refresh=new Button { Text="Обновить", AutoSize=true }; refresh.Click+=(s,e)=>LoadRows(); var save=new Button { Text="Сохранить", AutoSize=true }; save.Click+=SaveRows;
            bar.Controls.Add(refresh); bar.Controls.Add(save); Controls.Add(grid); Controls.Add(bar); LoadRows();
        }
        private void LoadRows()
        {
            try { using(var connection=TaxDatabase.OpenConnection()) { adapter=new SqlDataAdapter("SELECT * FROM dbo.["+table+"]",connection); adapter.MissingSchemaAction=MissingSchemaAction.AddWithKey; var builder=new SqlCommandBuilder(adapter); data=new DataTable(); adapter.FillSchema(data,SchemaType.Source); adapter.Fill(data); grid.DataSource=data; } }
            catch(Exception ex) { MessageBox.Show("Не удалось загрузить данные: "+ex.Message,"Ошибка",MessageBoxButtons.OK,MessageBoxIcon.Error); }
        }
        private void SaveRows(object sender, EventArgs e)
        {
            try { grid.EndEdit(); using(var connection=TaxDatabase.OpenConnection()) { adapter.SelectCommand.Connection=connection; using(var builder=new SqlCommandBuilder(adapter)) adapter.Update(data); } MessageBox.Show("Изменения сохранены.","Готово",MessageBoxButtons.OK,MessageBoxIcon.Information); LoadRows(); }
            catch(Exception ex) { MessageBox.Show("Изменения не сохранены. Проверьте обязательные поля и связанные записи.\r\n"+ex.Message,"Ошибка сохранения",MessageBoxButtons.OK,MessageBoxIcon.Error); }
        }
    }

    internal sealed class AccountsForm : Form
    {
        private readonly TextBox login=new TextBox(), display=new TextBox(), password=new TextBox(); private readonly ComboBox role=new ComboBox(); private readonly DataGridView grid=new DataGridView(); private DataTable accounts;
        internal AccountsForm()
        {
            Text="Учетные записи"; StartPosition=FormStartPosition.CenterParent; Width=780; Height=540;
            var panel=new FlowLayoutPanel { Dock=DockStyle.Top, Height=115, Padding=new Padding(8), WrapContents=true };
            panel.Controls.Add(new Label { Text="Логин",AutoSize=true }); login.Width=120; panel.Controls.Add(login);
            panel.Controls.Add(new Label { Text="Имя",AutoSize=true }); display.Width=160; panel.Controls.Add(display);
            panel.Controls.Add(new Label { Text="Пароль",AutoSize=true }); password.Width=130; password.UseSystemPasswordChar=true; panel.Controls.Add(password);
            panel.Controls.Add(new Label { Text="Роль",AutoSize=true }); role.Width=120; role.DropDownStyle=ComboBoxStyle.DropDownList; role.Items.AddRange(new object[]{"Инспектор","Администратор"}); role.SelectedIndex=0; panel.Controls.Add(role);
            var add=new Button { Text="Добавить учетную запись",AutoSize=true }; add.Click+=AddAccount; panel.Controls.Add(add);
            grid.Dock=DockStyle.Fill; grid.ReadOnly=true; grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill; Controls.Add(grid); Controls.Add(panel); LoadAccounts();
        }
        private void LoadAccounts() { try { using(var c=TaxDatabase.OpenConnection()) using(var a=new SqlDataAdapter("SELECT AccountId,Login,DisplayName,RoleName,FailedAttempts,CASE WHEN LockedUntil='19000101' THEN NULL ELSE LockedUntil END AS LockedUntil FROM dbo.Accounts ORDER BY Login",c)) { accounts=new DataTable(); a.Fill(accounts); grid.DataSource=accounts; } } catch(Exception ex) { MessageBox.Show("Не удалось загрузить учетные записи: "+ex.Message); } }
        private void AddAccount(object sender, EventArgs e)
        {
            if(String.IsNullOrWhiteSpace(login.Text)||String.IsNullOrWhiteSpace(display.Text)||String.IsNullOrEmpty(password.Text)) { MessageBox.Show("Заполните логин, имя и пароль."); return; }
            try { using(var c=TaxDatabase.OpenConnection()) { using(var check=new SqlCommand("SELECT COUNT(*) FROM dbo.Accounts WHERE Login=@login",c)) { check.Parameters.Add("@login",SqlDbType.NVarChar,50).Value=login.Text.Trim(); if((int)check.ExecuteScalar()>0) { MessageBox.Show("Пользователь с таким логином уже существует.","Дубликат",MessageBoxButtons.OK,MessageBoxIcon.Warning); return; } }
                using(var insert=new SqlCommand("INSERT dbo.Accounts(Login,PasswordHash,DisplayName,RoleName) VALUES(@login,@hash,@display,@role)",c)) { insert.Parameters.Add("@login",SqlDbType.NVarChar,50).Value=login.Text.Trim(); insert.Parameters.Add("@hash",SqlDbType.Char,64).Value=TaxDatabase.HashPassword(password.Text); insert.Parameters.Add("@display",SqlDbType.NVarChar,100).Value=display.Text.Trim(); insert.Parameters.Add("@role",SqlDbType.NVarChar,30).Value=role.Text; insert.ExecuteNonQuery(); } }
                login.Clear(); password.Clear(); display.Clear(); LoadAccounts(); MessageBox.Show("Учетная запись добавлена.");
            } catch(Exception ex) { MessageBox.Show("Не удалось добавить учетную запись: "+ex.Message,"Ошибка",MessageBoxButtons.OK,MessageBoxIcon.Error); }
        }
    }
}
