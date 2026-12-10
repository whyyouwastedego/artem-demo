using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    internal sealed class TaxLoginForm : Form
    {
        private const int ImageWidth = 600;
        private const int ImageHeight = 240;
        private const int PieceWidth = 78;
        private const int PieceHeight = 72;
        private const int SlotX = 420;
        private const int SlotY = 92;
        private const int PieceStartX = 8;
        private const int CueBannerMessage = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private readonly TextBox login = new TextBox();
        private readonly TextBox password = new TextBox();
        private readonly PictureBox captcha = new PictureBox();
        private readonly PictureBox piece = new PictureBox();
        private readonly TrackBar slider = new TrackBar();
        private Bitmap source;
        private Bitmap pieceImage;

        internal TaxLoginForm()
        {
            Text = string.Empty;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(650, 430);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            BackColor = Color.FromArgb(247, 248, 250);

            captcha.SetBounds(25, 20, ImageWidth, ImageHeight);
            captcha.SizeMode = PictureBoxSizeMode.StretchImage;
            captcha.BorderStyle = BorderStyle.None;

            piece.SizeMode = PictureBoxSizeMode.StretchImage;
            piece.BorderStyle = BorderStyle.FixedSingle;
            captcha.Controls.Add(piece);

            slider.SetBounds(20, 265, 610, 40);
            slider.Minimum = 0;
            slider.Maximum = SlotX - PieceStartX;
            slider.TickStyle = TickStyle.None;
            slider.ValueChanged += (s, e) => piece.Left = PieceStartX + slider.Value;

            StyleInput(login);
            StyleInput(password);
            login.SetBounds(25, 315, 290, 34);
            password.SetBounds(335, 315, 290, 34);
            password.UseSystemPasswordChar = true;

            var submit = new Button
            {
                Text = "Войти",
                Bounds = new Rectangle(255, 370, 140, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(35, 39, 47),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            submit.FlatAppearance.BorderSize = 0;
            submit.Click += LoginClick;

            Controls.AddRange(new Control[] { captcha, slider, login, password, submit });
            BuildCaptcha();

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

        private void BuildCaptcha()
        {
            string imagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "captcha_champion.jpg");
            if (!File.Exists(imagePath))
                throw new FileNotFoundException("Не найден файл captcha_champion.jpg рядом с приложением.", imagePath);

            using (var original = Image.FromFile(imagePath))
            {
                source = new Bitmap(ImageWidth, ImageHeight);
                using (var g = Graphics.FromImage(source))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.DrawImage(original, new Rectangle(0, 0, ImageWidth, ImageHeight));
                }
            }

            pieceImage = new Bitmap(PieceWidth, PieceHeight);
            using (var g = Graphics.FromImage(pieceImage))
            {
                g.DrawImage(source,
                    new Rectangle(0, 0, PieceWidth, PieceHeight),
                    new Rectangle(SlotX, SlotY, PieceWidth, PieceHeight),
                    GraphicsUnit.Pixel);
            }

            using (var g = Graphics.FromImage(source))
            using (var fill = new SolidBrush(Color.FromArgb(155, 15, 18, 24)))
            using (var outline = new Pen(Color.White, 2))
            {
                g.FillRectangle(fill, SlotX, SlotY, PieceWidth, PieceHeight);
                g.DrawRectangle(outline, SlotX + 1, SlotY + 1, PieceWidth - 2, PieceHeight - 2);
            }

            captcha.Image = source;
            piece.Image = pieceImage;
            piece.SetBounds(PieceStartX, SlotY, PieceWidth, PieceHeight);
            piece.BringToFront();
            slider.Value = 0;
        }

        private void LoginClick(object sender, EventArgs e)
        {
            if (Math.Abs(piece.Left - SlotX) > 7)
            {
                MessageBox.Show("Совместите фрагмент с пустым местом.", "Проверка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                if (source != null) source.Dispose();
                if (pieceImage != null) pieceImage.Dispose();
            }
            base.Dispose(disposing);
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
