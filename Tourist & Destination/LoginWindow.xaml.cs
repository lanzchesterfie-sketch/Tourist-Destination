using System.Windows;
using System.Windows.Input;

namespace Tourist___Destination
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            txtUsername.Focus();
        }

        private void btnLogin_Click(object sender, RoutedEventArgs e)
            => AttemptLogin();

        private void Input_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                AttemptLogin();
        }

        private void AttemptLogin()
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Password;

            // Validation
            if (string.IsNullOrEmpty(username))
            {
                ShowError("Please enter your username.");
                txtUsername.Focus();
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                ShowError("Please enter your password.");
                txtPassword.Focus();
                return;
            }

            if (password.Length < 6)
            {
                ShowError("Password must be at least 6 characters.");
                txtPassword.Focus();
                return;
            }

            try
            {
                if (SqlHelper.ValidateAdmin(username, password))
                {
                    var main = new MainWindow(username);
                    main.Show();
                    Close();
                }
                else
                {
                    ShowError("Invalid username or password. Please try again.");
                    txtPassword.Clear();
                    txtPassword.Focus();
                }
            }
            catch (System.Exception ex)
            {
                ShowError($"Database connection error: {ex.Message}");
            }
        }

        private void ShowError(string message)
        {
            txtError.Text = message;
            pnlError.Visibility = Visibility.Visible;
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
            => Close();
    }
}