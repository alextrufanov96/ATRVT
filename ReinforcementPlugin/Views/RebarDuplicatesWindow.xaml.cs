using System.Windows;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using ReinforcementPlugin.ViewModels;

namespace ReinforcementPlugin.Views
{
    /// <summary>
    /// Логика взаимодействия для RebarDuplicatesWindow.xaml
    /// </summary>
    public partial class RebarDuplicatesWindow : Window
    {
        private readonly RebarDuplicatesViewModel _viewModel;

        public RebarDuplicatesWindow(UIDocument uiDoc, Document doc)
        {
            InitializeComponent();
            
            _viewModel = new RebarDuplicatesViewModel(uiDoc, doc);
            DataContext = _viewModel;
            
            Owner = Application.Current.MainWindow;
        }
    }
}
