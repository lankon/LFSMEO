using System.Windows.Forms;

namespace ProbeTester.Base
{
    public interface IF_OperationTips
    {
        void ShowForm(string title, string message);
        void HideForm();
        void CloseForm();
        DialogResult GetResult();
    }
}
