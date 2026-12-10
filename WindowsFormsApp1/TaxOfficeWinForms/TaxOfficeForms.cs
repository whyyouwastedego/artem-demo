using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    internal sealed class TaxLoginForm : Form
    {
        private readonly TextBox login = new TextBox();
        private readonly TextBox password = new TextBox();
        private readonly PictureBox captcha = new PictureBox();
        private readonly PictureBox piece = new PictureBox();
        private readonly TrackBar slider = new TrackBar();
        private Bitmap source;
        private const int SlotX = 320, SlotY = 70, PieceW = 80, PieceH = 65;
        internal TaxLoginForm()
        {
            Text = "Налоговая инспекция — вход"; StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(680, 570); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
            var title = new Label { Text = "Вход в систему налоговой инспекции", Font = new Font("Segoe UI", 16, FontStyle.Bold), AutoSize = true, Location = new Point(28, 20) };
            var loginLabel = new Label { Text = "Логин", AutoSize = true, Location = new Point(32, 80) }; login.SetBounds(32, 105, 245, 28);
            var passLabel = new Label { Text = "Пароль", AutoSize = true, Location = new Point(32, 150) }; password.SetBounds(32, 175, 245, 28); password.UseSystemPasswordChar = true;
            captcha.SetBounds(32, 225, 600, 240); captcha.BorderStyle = BorderStyle.FixedSingle; captcha.SizeMode = PictureBoxSizeMode.Normal;
            piece.SizeMode = PictureBoxSizeMode.Normal; piece.BackColor = Color.Transparent; captcha.Controls.Add(piece);
            var sliderLabel = new Label { Text = "Сдвиньте фрагмент на свободное место", AutoSize = true, Location = new Point(32, 475) };
            slider.SetBounds(28, 492, 600, 42); slider.Minimum = 0; slider.Maximum = 390; slider.TickFrequency = 30; slider.ValueChanged += (s,e) => { piece.Left = 5 + slider.Value; };
            var button = new Button { Text = "Войти", Bounds = new Rectangle(32, 535, 245, 30) }; button.Click += LoginClick;
            Controls.AddRange(new Control[] { title, loginLabel, login, passLabel, password, captcha, sliderLabel, slider, button });
            BuildCaptcha();
        }
        private void BuildCaptcha()
        {
            source = new Bitmap(600, 240);
            using (var g = Graphics.FromImage(source))
            using (var pen = new Pen(Color.FromArgb(210, 220, 228), 1))
            using (var brush = new SolidBrush(Color.FromArgb(246, 248, 249)))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Color.White); g.FillRectangle(brush, 0, 0, 600, 240);
                for (int x=0;x<600;x+=30) g.DrawLine(pen,x,0,x,240);
                for (int y=0;y<240;y+=30) g.DrawLine(pen,0,y,600,y);
                g.DrawString("НАЛОГОВАЯ ИНСПЕКЦИЯ", new Font("Segoe UI", 16, FontStyle.Bold), Brushes.DarkSlateBlue, 32, 22);
                g.DrawString("Проверка декларации", new Font("Segoe UI", 12), Brushes.DarkSlateGray, 34, 58);
                g.FillRectangle(Brushes.LightSteelBlue, 55, 108, 170, 86); g.DrawRectangle(Pens.SteelBlue,55,108,170,86);
                g.DrawString("ДЕКЛАРАЦИЯ", new Font("Segoe UI", 11, FontStyle.Bold), Brushes.Navy, 70, 120);
                for(int i=0;i<3;i++) g.DrawLine(Pens.SlateGray,72,150+i*13,200,150+i*13);
                g.FillRectangle(Brushes.Honeydew, 345, 112, 175, 82); g.DrawRectangle(Pens.SeaGreen,345,112,175,82);
                g.DrawString("ПЛАТЕЖИ", new Font("Segoe UI", 11, FontStyle.Bold), Brushes.DarkGreen, 365, 127);
                g.DrawString("КВИТАНЦИЯ", new Font("Segoe UI", 9), Brushes.Black, 365, 157);
            }
            var crop = new Bitmap(PieceW,PieceH); using(var g=Graphics.FromImage(crop)) g.DrawImage(source,new Rectangle(0,0,PieceW,PieceH),new Rectangle(SlotX,SlotY,PieceW,PieceH),GraphicsUnit.Pixel);
            using (var g = Graphics.FromImage(source)) { g.FillRectangle(Brushes.Gainsboro, SlotX, SlotY, PieceW, PieceH); g.DrawRectangle(Pens.DimGray, SlotX, SlotY, PieceW, PieceH); }
            captcha.Image = source;
            piece.Image = crop; piece.SetBounds(5,SlotY,PieceW,PieceH); slider.Value = 0;
        }
        private void LoginClick(object sender, EventArgs e)
        {
            if (piece.Left < SlotX-7 || piece.Left > SlotX+7) { MessageBox.Show("Сначала сдвиньте фрагмент CAPTCHA в пустое место.", "Проверка", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (String.IsNullOrWhiteSpace(login.Text) || String.IsNullOrWhiteSpace(password.Text)) { MessageBox.Show("Заполните логин и пароль.", "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            try
            {
                string result;
                if (!TaxDatabase.Authenticate(login.Text.Trim(), password.Text, out result)) { MessageBox.Show(result, "Ошибка входа", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
                Hide(); using (var menu = new MainMenuForm(result)) menu.ShowDialog(this); Close();
            }
            catch (Exception ex) { MessageBox.Show("Не удалось подключиться к базе данных. Проверьте SQL Server и строку подключения.\r\n" + ex.Message, "Ошибка подключения", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
        protected override void Dispose(bool disposing) { if(disposing && source!=null) source.Dispose(); base.Dispose(disposing); }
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


