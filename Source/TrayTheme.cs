using System.Drawing;
using Forms=System.Windows.Forms;
namespace Liquid {
sealed class TrayTheme:Forms.ProfessionalColorTable {
    readonly Color background,hover,outline;
    TrayTheme(){
        var c=((System.Windows.Media.SolidColorBrush)Surface.PopupBrush).Color;
        background=Color.FromArgb(c.R,c.G,c.B);
        hover=Core.C.Theme==4?Color.FromArgb(212,233,248):Color.FromArgb(53,85,104);
        outline=Core.C.Theme==4?Color.FromArgb(150,185,212):Color.FromArgb(84,117,145);
    }
    public override Color ToolStripDropDownBackground {get{return background;}}
    public override Color MenuBorder {get{return outline;}}
    public override Color MenuItemSelected {get{return hover;}}
    public override Color MenuItemBorder {get{return hover;}}
    internal static void Style(Forms.ContextMenuStrip menu){
        var theme=new TrayTheme();
        menu.ShowImageMargin=false;
        menu.BackColor=theme.background;
        menu.ForeColor=Core.C.Theme==4?Color.FromArgb(16,20,36):Color.White;
        menu.Renderer=new Forms.ToolStripProfessionalRenderer(theme);
        menu.ItemAdded+=delegate(object o,Forms.ToolStripItemEventArgs e){
            e.Item.ForeColor=menu.ForeColor;e.Item.Padding=new Forms.Padding(10,6,10,6);
        };
    }
}
}
