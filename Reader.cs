using System;
using System.Windows.Automation;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Automation.Text;
using System.Text;

class ReadControls {
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
    static readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 16000000 };

    static int Main(string[] args) {
        SetProcessDpiAwarenessContext(new IntPtr(-4));
        Console.OutputEncoding = new UTF8Encoding(false);
        Console.InputEncoding = new UTF8Encoding(false);
        try {
            var root = AutomationElement.FromHandle(new IntPtr(long.Parse(args[0])));
            if (args.Length == 2 && args[1] == "close") {
                ((WindowPattern)root.GetCurrentPattern(WindowPattern.Pattern)).Close();
                Console.Write("ok");
            } else Read(root, args);
            return 0;
        } catch (Exception e) {
            Console.Error.WriteLine(e.GetType().Name);
            return 2;
        }
    }

    static string Act(AutomationElement a, string op, string value) {
        object p;
        if (op == "focus") { a.SetFocus(); return "ok"; }
        if (op == "set" && a.TryGetCurrentPattern(ValuePattern.Pattern,out p)) {
            var v=(ValuePattern)p;
            if (v.Current.IsReadOnly) return "readonly";
            v.SetValue(value);
            return "ok";
        }
        if (op=="scroll" && a.TryGetCurrentPattern(ScrollPattern.Pattern,out p)) {
            ((ScrollPattern)p).SetScrollPercent(ScrollPattern.NoScroll,Int32.Parse(value));
            return "ok";
        }
        if ((op=="expand" || op=="collapse" || op=="options" || op=="pick")
            && a.TryGetCurrentPattern(ExpandCollapsePattern.Pattern,out p)) {
            var ex=(ExpandCollapsePattern)p;
            if(op=="collapse") {ex.Collapse();return "ok";}
            if(ex.Current.ExpandCollapseState!=ExpandCollapseState.Expanded) ex.Expand();
            if(op=="expand") return "ok";
            System.Threading.Thread.Sleep(180);
            var items=a.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ListItem)).Cast<AutomationElement>().ToList();
            if(op=="options") return json.Serialize(items.Select(i=>i.Current.Name).ToArray());
            var match=items.Single(i=>i.Current.Name==value && i.Current.IsEnabled);
            ((SelectionItemPattern)match.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
            return "ok";
        }
        if(op!="activate") return "unsupported";
        if(a.TryGetCurrentPattern(SelectionItemPattern.Pattern,out p)) ((SelectionItemPattern)p).Select();
        else if(a.TryGetCurrentPattern(InvokePattern.Pattern,out p)) ((InvokePattern)p).Invoke();
        else if(a.TryGetCurrentPattern(TogglePattern.Pattern,out p)) ((TogglePattern)p).Toggle();
        else if(a.TryGetCurrentPattern(ExpandCollapsePattern.Pattern,out p)) ((ExpandCollapsePattern)p).Expand();
        else return "unsupported";
        return "ok";
    }

    static void Read(AutomationElement root,string[] args) {
        var rows=new List<object>();
        var cache=new CacheRequest();
        foreach(var prop in new[]{AutomationElement.NameProperty, AutomationElement.AutomationIdProperty,
            AutomationElement.ControlTypeProperty,AutomationElement.BoundingRectangleProperty,
            AutomationElement.IsEnabledProperty,AutomationElement.IsPasswordProperty,AutomationElement.IsOffscreenProperty,
            SelectionItemPattern.IsSelectedProperty,TogglePattern.ToggleStateProperty,AutomationElement.HasKeyboardFocusProperty,
            ScrollPattern.VerticalScrollPercentProperty,ScrollPattern.VerticalViewSizeProperty,
            ExpandCollapsePattern.ExpandCollapseStateProperty})
            cache.Add(prop);
        AutomationElementCollection controls;
        using(cache.Activate()) controls=root.FindAll(TreeScope.Descendants,Automation.ControlViewCondition);
        foreach(AutomationElement a in controls) {
            var e=a.Cached;
            var b=e.BoundingRectangle;
            if(e.IsOffscreen || e.IsPassword || b.IsEmpty || b.Width<1 || b.Height<1) continue;
            string role=e.ControlType.ProgrammaticName.Substring(12);
            if(role=="TitleBar" || role=="ScrollBar" || role=="Thumb") continue;
            int x=(int)(b.X+b.Width/2), y=(int)(b.Y+b.Height/2);
            if(args.Length>=6) {
                if(x==int.Parse(args[1]) && y==int.Parse(args[2]) && role==args[3]
                    && e.Name==args[4] && e.AutomationId==args[5] && e.IsEnabled){
                    Console.Write(Act(a,args.Length==6?"activate":args[6],args.Length==6?"":Console.In.ReadToEnd()));
                    return;
                }
                continue;
            }
            string value="";
            try {
                object vp;
                if(role=="Edit" || role=="Document") {
                    if(a.TryGetCurrentPattern(ValuePattern.Pattern,out vp)) value=((ValuePattern)vp).Current.Value;
                    else if(a.TryGetCurrentPattern(TextPattern.Pattern,out vp)) {
                        var range=((TextPattern)vp).DocumentRange;
                        range.MoveEndpointByRange(TextPatternRangeEndpoint.Start,range,TextPatternRangeEndpoint.End);
                        range.MoveEndpointByUnit(TextPatternRangeEndpoint.Start,TextUnit.Character,-12000);
                        value=range.GetText(12000);
                    }
                } else if(role=="ComboBox" && a.TryGetCurrentPattern(SelectionPattern.Pattern,out vp))
                    value=String.Join(",",((SelectionPattern)vp).Current.GetSelection().Select(i=>i.Current.Name));
            } catch (ElementNotAvailableException) {continue;}
              catch (InvalidOperationException) {}
              catch (COMException) {}
            bool selected=Object.Equals(a.GetCachedPropertyValue(SelectionItemPattern.IsSelectedProperty,true),true);
            var toggle=a.GetCachedPropertyValue(TogglePattern.ToggleStateProperty,true);
            var scroll=a.GetCachedPropertyValue(ScrollPattern.VerticalScrollPercentProperty,true);
            var view=a.GetCachedPropertyValue(ScrollPattern.VerticalViewSizeProperty,true);
            var expand=a.GetCachedPropertyValue(ExpandCollapsePattern.ExpandCollapseStateProperty,true);
            rows.Add(new {role,selected,value,name=e.Name,id=e.AutomationId,enabled=e.IsEnabled,x,y,
                width=(int)b.Width,height=(int)b.Height,focused=e.HasKeyboardFocus,view=view is double?(double)view:100,
                toggle=toggle is ToggleState?toggle.ToString():null,scroll=scroll is double?(double)scroll:-1,
                expand=expand is ExpandCollapseState?expand.ToString():null});
        }
        Console.Write(args.Length>=6?"stale":json.Serialize(rows));
    }
}

