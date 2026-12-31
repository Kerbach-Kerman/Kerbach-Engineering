// What a designer window must be told about a family of parts: its tabs and choices, its drawing, its figures. The window (DesignerWindow.cs) knows nothing else.
// A design is one line of text, such as "banks:2 per:9" (no = in it, because it is saved as a value in KSP's files). ../engines/EngineFamily.cs is the first family.
using System.Collections.Generic;

namespace KerbachEngineering.Design
{
    /// <summary>One button. part: the name of the part that unlocks it, or null; off: why it does not go with the other choices, or null.</summary>
    public class Option
    {
        public string value, title, hint, part, off, country;
        /// <summary>Set: the choice is refused, but it can be clicked and the window then shows this text below the buttons.</summary>
        public string why;
        public int era = -1;                                    // of Catalog.Eras; for a long list with a search
        public Option(object value, string title, string hint = null, string part = null, string off = null) { this.value = System.Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture); this.title = title; this.hint = hint; this.part = part; this.off = off; }
    }

    /// <summary>One row of a tab: buttons, a list with a search (search = true), a slider (most above least), or only text.</summary>
    public class Row
    {
        public string key, title, text;                         // text: beside a slider, or alone
        public List<Option> options;
        public bool search, tall, tight;                       // tall: hints on the buttons even if there are more than five; tight: narrow buttons
        public float least, most, step;
    }

    public class DesignTab { public string id, title; public List<Row> rows = new List<Row>(); }

    public class Dial { public string title, unit; public float value; public int decimals; public Dial(string title, float value, string unit = "", int decimals = 0) { this.title = title; this.value = value; this.unit = unit; this.decimals = decimals; } }

    /// <summary>uses: what takes the room, in the order of the bar; colors as 0xRRGGBB.</summary>
    public class RoomBar { public string title; public double room; public string[] uses; public double[] use; public int[] colors; public double Used { get { double s = 0; foreach (double u in use) s += u; return s; } } }

    /// <summary>cures: title, key, value.</summary>
    public class Trouble { public string tab, title, text; public List<string[]> cures = new List<string[]>(); }

    public abstract class DesignFamily
    {
        public abstract string Header { get; }                  // of the window
        public abstract string FirstTab { get; }
        public abstract string Name(string design);
        public abstract string Get(string design, string key);
        /// <summary>The design with one choice changed, and others with it if they no longer go together.</summary>
        public abstract string Set(string design, string key, string value);
        public abstract List<DesignTab> Tabs(string design);
        public abstract Sketch Draw(string design);
        public abstract List<Dial> Figures(string design);
        /// <summary>A line at the bottom of the window, and what is wrong with the design, or null.</summary>
        public abstract string Note(string design);
        public abstract string Warning(string design);

        // ---- only for families that need more; the others leave these alone
        /// <summary>Goes up when something changes that belongs to the window and not to the design, such as the plate that is looked at.</summary>
        public virtual int Seen { get { return 0; } }
        /// <summary>Bars above the drawing that show how much room is used, or null.</summary>
        public virtual List<RoomBar> Bars(string design) { return null; }
        /// <summary>Everything that is wrong with the design, each with ways to put it right, or null. Shown by a button at the bottom.</summary>
        public virtual List<Trouble> Troubles(string design) { return null; }
        /// <summary>Which pieces of the drawing are lit while a tab is open. A piece named "tab:key:value" opens the tab and makes that choice when clicked.</summary>
        public virtual string Lit(string design, string tab) { return tab; }
        // the tab's height (its rows scroll if there are more), the width of the rows' names and of the sliders
        public virtual float High { get { return 232; } }
        public virtual float NameWide { get { return 92; } }
        public virtual float SlideWide { get { return 280; } }
    }
}
