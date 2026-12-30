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
    }
}
