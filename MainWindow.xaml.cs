using System.Windows;
using System.Windows.Controls;
using QuranPlayer.ViewModels;

namespace QuranPlayer
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // Set the DataContext to your ViewModel
            DataContext = new MainViewModel();
        }

        // Handle seek bar mouse down (pause updating while dragging)
        private void SeekSlider_PreviewMouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (DataContext is MainViewModel vm)
                vm.BeginSeek();
        }

        // Handle seek bar mouse up (apply new position)
        private void SeekSlider_PreviewMouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (DataContext is MainViewModel vm)
                vm.EndSeek();
        }
    }
}
