using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace MarkdownBook.Editor.UI.Extra
{
    class ExtraData
    {
        public static string NUNS = "\n\n\n\n\n\n\n\n\n\n\n\n";

        public static T FindAncestor<T>(DependencyObject current)
    where T : DependencyObject
        {
            while (current != null)
            {
                if (current is T ancestor)
                    return ancestor;
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }

    }

}
