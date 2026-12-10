from reportlab.pdfgen import canvas
from reportlab.lib.pagesizes import A3, landscape
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib import colors
from reportlab.lib.colors import HexColor
from reportlab.lib.units import mm

out = r'C:\Users\gokyho\Desktop\приколы\artem\WindowsFormsApp1\Docs\TaxOfficeDB_ER_Diagram.pdf'
pdfmetrics.registerFont(TTFont('Arial', r'C:\Windows\Fonts\arial.ttf'))
pdfmetrics.registerFont(TTFont('Arial-Bold', r'C:\Windows\Fonts\arialbd.ttf'))
W,H=landscape(A3)
c=canvas.Canvas(out,pagesize=(W,H))
c.setTitle('ER-диаграмма базы данных TaxOfficeDB')
c.setFont('Arial-Bold',20); c.setFillColor(HexColor('#17324D')); c.drawString(26*mm,H-22*mm,'Налоговая инспекция — структура базы данных')
c.setFont('Arial',10); c.setFillColor(HexColor('#526273')); c.drawString(26*mm,H-29*mm,'Первичные ключи отмечены PK, внешние ключи — FK. Семь таблиц.')
# Coordinates in mm from bottom-left; entity box = 74 x 43 mm.
boxw,boxh=74*mm,43*mm
items={
 'Taxpayers':(168*mm,220*mm,'Налогоплательщики',['PK TaxpayerId','TaxpayerType, FullName','TaxNumber (UNIQUE)','Phone, Email, RegisteredOn']),
 'TaxTypes':(272*mm,220*mm,'Виды налогов',['PK TaxTypeId','TypeName (UNIQUE)','RatePercent','Description']),
 'Declarations':(168*mm,132*mm,'Декларации',['PK DeclarationId','FK TaxpayerId, FK TaxTypeId','TaxYear, FiledOn','DeclaredAmount, Status']),
 'Payments':(272*mm,132*mm,'Платежи',['PK PaymentId','FK DeclarationId, FK TaxpayerId','PaymentDate, Amount','PaymentStatus']),
 'Inspections':(64*mm,132*mm,'Проверки',['PK InspectionId','FK TaxpayerId','StartedOn, CompletedOn','InspectionStatus, Result']),
 'Accounts':(64*mm,220*mm,'Учетные записи',['PK AccountId','Login (UNIQUE)','PasswordHash, DisplayName','RoleName, FailedAttempts, LockedUntil']),
 'Notes':(168*mm,44*mm,'Заметки API',['PK NoteId','Login, Title, NoteText','CreatedAt, DueDate']),
}
# connector edges behind boxes
c.setStrokeColor(HexColor('#53728C')); c.setLineWidth(1.2)
def line(a,b):
    x1,y1=items[a][0]+boxw/2,items[a][1]
    x2,y2=items[b][0]+boxw/2,items[b][1]+boxh
    c.line(x1,y1,x2,y2)
line('Taxpayers','Declarations'); line('TaxTypes','Declarations'); line('Declarations','Payments'); line('Taxpayers','Payments'); line('Taxpayers','Inspections')
for key,(x,y,title,fields) in items.items():
    c.setFillColor(colors.white); c.setStrokeColor(HexColor('#53728C')); c.roundRect(x,y,boxw,boxh,3*mm,stroke=1,fill=1)
    c.setFillColor(HexColor('#E8EFF5')); c.roundRect(x,y+boxh-10*mm,boxw,10*mm,3*mm,stroke=0,fill=1)
    c.setFillColor(HexColor('#17324D')); c.setFont('Arial-Bold',11); c.drawString(x+4*mm,y+boxh-7*mm,title)
    c.setFillColor(HexColor('#273746')); c.setFont('Arial',9)
    for i,field in enumerate(fields): c.drawString(x+4*mm,y+boxh-17*mm-i*6*mm,field)
c.setFont('Arial',8); c.setFillColor(HexColor('#526273')); c.drawString(26*mm,16*mm,'Связи: налогоплательщик → декларации, платежи и проверки; вид налога → декларации; декларация → платежи.')
c.save()

