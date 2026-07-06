using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FsrpcDiagram.UI.ViewModel
{
    public class CommonHistoryPhraseViewModel : BaseViewModel
    {
        public List<string> Phrases
        {
            get; set;
        }

        public CommonHistoryPhraseViewModel()
        {
            Phrases = new List<string>();
        }
    }
}
