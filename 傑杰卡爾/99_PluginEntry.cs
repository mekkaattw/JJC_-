using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.ApplicationServices;

namespace JJC
{
    public class PluginEntry : IExtensionApplication
    {
        public void Initialize()
        {
            var ed = Application.DocumentManager.MdiActiveDocument?.Editor;
            ed?.WriteMessage("\n[JJC] Plugin Initialize");

            // Ribbon ªì©l¤Æ
            Application.Idle += OnIdle;
            Application.DocumentManager.DocumentCreated += OnDocCreated;
        }

        private void OnDocCreated(object sender, DocumentCollectionEventArgs e)
        {
            TryEnsureRibbon();
        }

        private void OnIdle(object sender, System.EventArgs e)
        {
            Application.Idle -= OnIdle;
            TryEnsureRibbon();
        }

        private void TryEnsureRibbon()
        {
            try { JjcRibbon.EnsureRibbon(); } catch (System.Exception ex) {
                var ed = Application.DocumentManager.MdiActiveDocument?.Editor;
                ed?.WriteMessage("\n[JJC Ribbon Error] " + ex.Message);
            }
        }

        public void Terminate()
        {
            Application.DocumentManager.DocumentCreated -= OnDocCreated;
        }
    }
}
