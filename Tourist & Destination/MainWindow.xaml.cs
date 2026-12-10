using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace Tourist___Destination
{
    public partial class MainWindow : Window
    {
        private readonly ObservableCollection<DestinationRow> _destinations = new();
        private readonly ObservableCollection<AccommodationRow> _accommodations = new();
        private readonly ObservableCollection<BookingRow> _bookings = new();
        private readonly ObservableCollection<RatingRow> _ratings = new();
        private DestinationRow? _modalDestination;
        private int _modalImgIndex;
        private string[] _previewImages = Array.Empty<string>();
        private int _previewImgIndex;

        public MainWindow(string adminName = "Admin")
        {
            InitializeComponent();
            txtAdminName.Text = $"Signed in as {adminName}";
            LoadAllFromDatabases();
            BindGrids();
            RefreshDashboard();
            RefreshRatingTally("All locations");
            navDashboard.IsChecked = true;
        }

        private void LoadAllFromDatabases()
        {
            try
            {
                _destinations.Clear();
                foreach (var d in SqlHelper.GetDestinations()) _destinations.Add(d);

                _accommodations.Clear();
                foreach (var a in SqlHelper.GetAccommodations()) _accommodations.Add(a);

                _bookings.Clear();
                foreach (var b in SqlHelper.GetBookings()) _bookings.Add(b);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"SQL Server error:\n{ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            try
            {
                _ratings.Clear();
                foreach (var r in MongoHelper.GetRatings()) _ratings.Add(r);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"MongoDB error:\n{ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // ------------------------------------------------------------
        // Custom Title Bar Controls
        // ------------------------------------------------------------
        private void btnMin_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

        private void btnMax_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            btnMax.Content = WindowState == WindowState.Maximized ? "❐" : "☐";
        }

        private void btnClose_Click(object sender, RoutedEventArgs e) => Close();

        // ------------------------------------------------------------
        // Navigation
        // ------------------------------------------------------------
        private void Nav_Checked(object sender, RoutedEventArgs e)
        {
            pnlDashboard.Visibility = Visibility.Collapsed;
            pnlDestinations.Visibility = Visibility.Collapsed;
            pnlAccommodations.Visibility = Visibility.Collapsed;
            pnlBookings.Visibility = Visibility.Collapsed;
            pnlRatings.Visibility = Visibility.Collapsed;

            switch (((RadioButton)sender).Name)
            {
                case nameof(navDashboard):
                    Show(pnlDashboard, "Dashboard", "Overview of bookings, ratings, and featured destinations");
                    RefreshDashboard();
                    break;
                case nameof(navDestinations):
                    Show(pnlDestinations, "Locations", "Manage tourist destinations and destination photos");
                    break;
                case nameof(navAccommodations):
                    Show(pnlAccommodations, "Accommodations", "Manage places to stay at each location");
                    break;
                case nameof(navBookings):
                    Show(pnlBookings, "Bookings", "Review guest reservations and assigned hosts");
                    break;
                case nameof(navRatings):
                    Show(pnlRatings, "Visitor Ratings", "Moderate reviews left by visitors");
                    break;
            }
        }

        private void Show(FrameworkElement panel, string title, string subtitle)
        {
            panel.Visibility = Visibility.Visible;
            txtPageTitle.Text = title;
            txtPageSubtitle.Text = subtitle;
            SetStatus("Ready");
        }

        private void SetStatus(string message) => txtStatus.Text = message;

        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Are you sure you want to sign out?", "Sign Out",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                new LoginWindow().Show();
                Close();
            }
        }

        // ------------------------------------------------------------
        // Clickable Dashboard & Destination Details Modal
        // ------------------------------------------------------------
        private void CardLocations_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => navDestinations.IsChecked = true;
        private void CardAccommodations_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => navAccommodations.IsChecked = true;
        private void CardBookings_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => navBookings.IsChecked = true;
        private void CardRatings_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => navRatings.IsChecked = true;

        private void FeaturedCard_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.DataContext is DestinationRow dest)
                OpenDestinationModal(dest);
        }

        private void OpenDestinationModal(DestinationRow dest)
        {
            _modalDestination = dest;
            _modalImgIndex = 0;

            txtModalName.Text = dest.Name;
            txtModalLocation.Text = dest.Location;
            txtModalCategory.Text = dest.Category;
            txtModalFee.Text = dest.EntranceFee == 0 ? "Free" : $"₱{dest.EntranceFee:N2}";
            txtModalDescription.Text = dest.Description;

            var locRatings = _ratings.Where(r => r.Destination == dest.Name).ToList();
            txtModalRating.Text = locRatings.Count == 0
                ? "No reviews yet"
                : $"{locRatings.Average(r => r.Rating):0.0} ★ ({locRatings.Count} reviews)";

            ShowModalImage();
            pnlDestModal.Visibility = Visibility.Visible;
        }

        private void ShowModalImage()
        {
            var imgs = _modalDestination?.ImageList ?? Array.Empty<string>();
            if (imgs.Length == 0)
            {
                imgModalPhoto.Source = null;
                txtModalImgCount.Text = "0 / 0";
                return;
            }

            _modalImgIndex = (_modalImgIndex % imgs.Length + imgs.Length) % imgs.Length;
            imgModalPhoto.Source = TryLoadBitmap(imgs[_modalImgIndex]);
            txtModalImgCount.Text = $"{_modalImgIndex + 1} / {imgs.Length}";
        }

        private void btnModalPrev_Click(object sender, RoutedEventArgs e)
        {
            _modalImgIndex--;
            ShowModalImage();
        }

        private void btnModalNext_Click(object sender, RoutedEventArgs e)
        {
            _modalImgIndex++;
            ShowModalImage();
        }

        private void LoadPreviewImage(string rawUrls)
        {
            _previewImages = string.IsNullOrWhiteSpace(rawUrls)
                ? Array.Empty<string>()
                : rawUrls.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            _previewImgIndex = 0;
            ShowPreviewImage();
        }

        private void ShowPreviewImage()
        {
            if (_previewImages.Length == 0)
            {
                imgDestPreview.Source = null;
                txtPreviewImgCount.Text = "0 / 0";
                return;
            }

            _previewImgIndex = (_previewImgIndex % _previewImages.Length + _previewImages.Length) % _previewImages.Length;
            imgDestPreview.Source = TryLoadBitmap(_previewImages[_previewImgIndex]);
            txtPreviewImgCount.Text = $"{_previewImgIndex + 1} / {_previewImages.Length}";
        }

        private void btnPrevImg_Click(object sender, RoutedEventArgs e)
        {
            _previewImgIndex--;
            ShowPreviewImage();
        }

        private void btnNextImg_Click(object sender, RoutedEventArgs e)
        {
            _previewImgIndex++;
            ShowPreviewImage();
        }

        private static BitmapImage? TryLoadBitmap(string path)
        {
            if (!Uri.TryCreate(path, UriKind.Absolute, out Uri? uri)) return null;
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = uri;
                bmp.EndInit();
                return bmp;
            }
            catch { return null; }
        }

        private void btnCloseModal_Click(object sender, RoutedEventArgs e) => pnlDestModal.Visibility = Visibility.Collapsed;

        private void btnModalViewReviews_Click(object sender, RoutedEventArgs e)
        {
            pnlDestModal.Visibility = Visibility.Collapsed;
            if (_modalDestination is null) return;
            navRatings.IsChecked = true;
            cmbRatingDestination.SelectedItem = _modalDestination.Name;
        }

        private void dgRecentBookings_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (dgRecentBookings.SelectedItem is not BookingRow b) return;
            navBookings.IsChecked = true;
            dgBookings.SelectedItem = b;
            dgBookings.ScrollIntoView(b);
        }

        private void dgTopRated_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (dgTopRated.SelectedItem is not TopRatedRow t) return;
            navRatings.IsChecked = true;
            cmbRatingDestination.SelectedItem = t.Destination;
        }

        // ------------------------------------------------------------
        // Locations (SQL Server CRUD)
        // ------------------------------------------------------------
        private void btnDestAdd_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtDestName.Text) || string.IsNullOrWhiteSpace(txtDestLocation.Text))
            {
                SetStatus("Please enter both a location name and place.");
                return;
            }
            if (!decimal.TryParse(txtDestFee.Text, out decimal fee)) fee = 0m;
            string category = (cmbDestCategory.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Park";

            try
            {
                var draft = new DestinationRow(0, txtDestName.Text.Trim(), txtDestLocation.Text.Trim(),
                    category, fee, txtDestDescription.Text.Trim(), txtDestImageUrl.Text.Trim());
                int newId = SqlHelper.AddDestination(draft);
                _destinations.Add(draft with { Id = newId });

                RefreshDropdowns();
                RefreshDashboard();
                btnDestClear_Click(sender, e);
                SetStatus($"Location #{newId} saved to SQL Server.");
            }
            catch (Exception ex) { SetStatus($"Error: {ex.Message}"); }
        }

        private void btnDestUpdate_Click(object sender, RoutedEventArgs e)
        {
            if (dgDestinations.SelectedItem is not DestinationRow selected)
            {
                SetStatus("Select a location to update.");
                return;
            }
            if (!decimal.TryParse(txtDestFee.Text, out decimal fee)) fee = selected.EntranceFee;
            string category = (cmbDestCategory.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? selected.Category;

            var updated = selected with
            {
                Name = txtDestName.Text.Trim(),
                Location = txtDestLocation.Text.Trim(),
                Category = category,
                EntranceFee = fee,
                Description = txtDestDescription.Text.Trim(),
                ImageUrl = txtDestImageUrl.Text.Trim()
            };

            try
            {
                SqlHelper.UpdateDestination(updated);
                _destinations[_destinations.IndexOf(selected)] = updated;
                RefreshDropdowns();
                RefreshDashboard();
                SetStatus($"Location #{updated.Id} updated in SQL Server.");
            }
            catch (Exception ex) { SetStatus($"Error: {ex.Message}"); }
        }

        private void btnDestDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgDestinations.SelectedItem is not DestinationRow selected)
            {
                SetStatus("Select a location to delete.");
                return;
            }
            if (MessageBox.Show($"Delete '{selected.Name}'?", "Confirm Delete",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

            try
            {
                SqlHelper.DeleteDestination(selected.Id);
                _destinations.Remove(selected);
                RefreshDropdowns();
                RefreshDashboard();
                btnDestClear_Click(sender, e);
                SetStatus("Location deleted from SQL Server.");
            }
            catch (Exception ex) { SetStatus($"Error: {ex.Message}"); }
        }

        private void btnDestClear_Click(object sender, RoutedEventArgs e)
        {
            txtDestName.Clear();
            txtDestLocation.Clear();
            cmbDestCategory.SelectedIndex = -1;
            txtDestFee.Clear();
            txtDestImageUrl.Clear();
            txtDestDescription.Clear();
            _previewImages = Array.Empty<string>();
            _previewImgIndex = 0;
            imgDestPreview.Source = null;
            txtPreviewImgCount.Text = "0 / 0";
            dgDestinations.SelectedItem = null;
            SetStatus("Form cleared.");
        }

        private void dgDestinations_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgDestinations.SelectedItem is not DestinationRow d) return;
            txtDestName.Text = d.Name;
            txtDestLocation.Text = d.Location;
            cmbDestCategory.SelectedItem = cmbDestCategory.Items.OfType<ComboBoxItem>()
                .FirstOrDefault(i => (string)i.Content == d.Category);
            txtDestFee.Text = d.EntranceFee.ToString("0.00");
            txtDestImageUrl.Text = d.ImageUrl;
            txtDestDescription.Text = d.Description;
            LoadPreviewImage(d.ImageUrl);
        }

        private void txtDestImageUrl_TextChanged(object sender, TextChangedEventArgs e)
            => LoadPreviewImage(txtDestImageUrl.Text.Trim());

        private void txtDestSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string q = txtDestSearch.Text.Trim();
            CollectionViewSource.GetDefaultView(_destinations).Filter = o =>
            {
                var d = (DestinationRow)o;
                return q.Length == 0
                    || d.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || d.Location.Contains(q, StringComparison.OrdinalIgnoreCase);
            };
        }

        // ------------------------------------------------------------
        // Accommodations (SQL Server CRUD)
        // ------------------------------------------------------------
        private void btnAccAdd_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtAccName.Text) || cmbAccDestination.SelectedItem is not string dest)
            {
                SetStatus("Enter an accommodation name and select a location.");
                return;
            }
            if (!decimal.TryParse(txtAccRate.Text, out decimal rate)) rate = 0m;
            if (!int.TryParse(txtAccRooms.Text, out int rooms)) rooms = 1;
            string type = (cmbAccType.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Hotel";

            try
            {
                var draft = new AccommodationRow(0, txtAccName.Text.Trim(), dest, type, rate, rooms);
                int newId = SqlHelper.AddAccommodation(draft);
                _accommodations.Add(draft with { Id = newId });
                RefreshDashboard();
                btnAccClear_Click(sender, e);
                SetStatus($"Accommodation #{newId} saved to SQL Server.");
            }
            catch (Exception ex) { SetStatus($"Error: {ex.Message}"); }
        }

        private void btnAccUpdate_Click(object sender, RoutedEventArgs e)
        {
            if (dgAccommodations.SelectedItem is not AccommodationRow selected)
            {
                SetStatus("Select an accommodation to update.");
                return;
            }
            if (!decimal.TryParse(txtAccRate.Text, out decimal rate)) rate = selected.NightlyRate;
            if (!int.TryParse(txtAccRooms.Text, out int rooms)) rooms = selected.Rooms;
            string dest = cmbAccDestination.SelectedItem as string ?? selected.Destination;
            string type = (cmbAccType.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? selected.Type;

            var updated = selected with { Name = txtAccName.Text.Trim(), Destination = dest, Type = type, NightlyRate = rate, Rooms = rooms };

            try
            {
                SqlHelper.UpdateAccommodation(updated);
                _accommodations[_accommodations.IndexOf(selected)] = updated;
                RefreshDashboard();
                SetStatus($"Accommodation #{updated.Id} updated in SQL Server.");
            }
            catch (Exception ex) { SetStatus($"Error: {ex.Message}"); }
        }

        private void btnAccDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgAccommodations.SelectedItem is not AccommodationRow selected)
            {
                SetStatus("Select an accommodation to delete.");
                return;
            }
            if (MessageBox.Show($"Delete '{selected.Name}'?", "Confirm Delete",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

            try
            {
                SqlHelper.DeleteAccommodation(selected.Id);
                _accommodations.Remove(selected);
                RefreshDashboard();
                btnAccClear_Click(sender, e);
                SetStatus("Accommodation deleted from SQL Server.");
            }
            catch (Exception ex) { SetStatus($"Error: {ex.Message}"); }
        }

        private void btnAccClear_Click(object sender, RoutedEventArgs e)
        {
            txtAccName.Clear();
            cmbAccDestination.SelectedIndex = -1;
            cmbAccType.SelectedIndex = -1;
            txtAccRate.Clear();
            txtAccRooms.Clear();
            dgAccommodations.SelectedItem = null;
            SetStatus("Form cleared.");
        }

        private void dgAccommodations_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgAccommodations.SelectedItem is not AccommodationRow a) return;
            txtAccName.Text = a.Name;
            cmbAccDestination.SelectedItem = a.Destination;
            cmbAccType.SelectedItem = cmbAccType.Items.OfType<ComboBoxItem>()
                .FirstOrDefault(i => (string)i.Content == a.Type);
            txtAccRate.Text = a.NightlyRate.ToString("0.00");
            txtAccRooms.Text = a.Rooms.ToString();
        }

        // ------------------------------------------------------------
        // Bookings (SQL Server)
        // ------------------------------------------------------------
        private void btnBookingConfirm_Click(object sender, RoutedEventArgs e) => UpdateBookingStatus("Confirmed");
        private void btnBookingCancel_Click(object sender, RoutedEventArgs e) => UpdateBookingStatus("Cancelled");

        private void UpdateBookingStatus(string newStatus)
        {
            if (dgBookings.SelectedItem is not BookingRow b)
            {
                SetStatus("Select a booking first.");
                return;
            }
            try
            {
                SqlHelper.UpdateBookingStatus(b.Id, newStatus);
                _bookings[_bookings.IndexOf(b)] = b with { Status = newStatus };
                RefreshDashboard();
                SetStatus($"Booking #{b.Id} marked as {newStatus} in SQL Server.");
            }
            catch (Exception ex) { SetStatus($"Error: {ex.Message}"); }
        }

        private void btnBookingDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgBookings.SelectedItem is not BookingRow b)
            {
                SetStatus("Select a booking to delete.");
                return;
            }
            if (MessageBox.Show($"Delete booking #{b.Id} for {b.Guest}?", "Confirm Delete",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

            try
            {
                SqlHelper.DeleteBooking(b.Id);
                _bookings.Remove(b);
                RefreshDashboard();
                SetStatus($"Booking #{b.Id} deleted from SQL Server.");
            }
            catch (Exception ex) { SetStatus($"Error: {ex.Message}"); }
        }

        private void cmbBookingStatus_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded) return;
            string status = ((ComboBoxItem)cmbBookingStatus.SelectedItem).Content.ToString()!;
            CollectionViewSource.GetDefaultView(_bookings).Filter = o =>
                status == "All" || ((BookingRow)o).Status == status;
        }

        // ------------------------------------------------------------
        // Visitor Ratings (MongoDB CRUD)
        // ------------------------------------------------------------
        private void btnRatingEdit_Click(object sender, RoutedEventArgs e)
        {
            if (dgRatings.SelectedItem is not RatingRow r)
            {
                SetStatus("Select a review to edit.");
                return;
            }

            string? updated = PromptForComment(r.Comment);
            if (updated is null) return;

            try
            {
                MongoHelper.UpdateComment(r.Id, updated);
                _ratings[_ratings.IndexOf(r)] = r with { Comment = updated };
                SetStatus("Review comment updated in MongoDB.");
            }
            catch (Exception ex) { SetStatus($"Error: {ex.Message}"); }
        }

        private void btnRatingDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgRatings.SelectedItem is not RatingRow r)
            {
                SetStatus("Select a review to remove.");
                return;
            }
            if (MessageBox.Show($"Remove review by {r.Visitor}?", "Confirm Remove",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

            try
            {
                MongoHelper.DeleteRating(r.Id);
                _ratings.Remove(r);
                RefreshDashboard();
                RefreshRatingTally(cmbRatingDestination.SelectedItem as string ?? "All locations");
                SetStatus("Review removed from MongoDB.");
            }
            catch (Exception ex) { SetStatus($"Error: {ex.Message}"); }
        }

        private void cmbRatingDestination_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded || cmbRatingDestination.SelectedItem is not string place) return;
            CollectionViewSource.GetDefaultView(_ratings).Filter = o =>
                place == "All locations" || ((RatingRow)o).Destination == place;
            RefreshRatingTally(place);
        }

        private void RefreshRatingTally(string place)
        {
            var filtered = place == "All locations"
                ? _ratings.ToList()
                : _ratings.Where(r => r.Destination == place).ToList();

            int total = filtered.Count;
            txtTallyTitle.Text = place.ToUpperInvariant();
            txtTallyAvg.Text = total == 0 ? "0.0" : filtered.Average(r => r.Rating).ToString("0.0");
            txtTallyTotal.Text = total == 1 ? "1 total review" : $"{total} total reviews";

            icRatingTally.ItemsSource = Enumerable.Range(1, 5).Reverse().Select(star =>
            {
                int count = filtered.Count(r => r.Rating == star);
                double pct = total == 0 ? 0 : (count * 100.0) / total;
                return new RatingTallyRow($"{star} ★", pct, $"{count} ({pct:0}%)");
            }).ToList();
        }

        private string? PromptForComment(string currentComment)
        {
            var dlg = new Window
            {
                Title = "Edit Review Comment",
                Width = 420,
                Height = 210,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize
            };
            var box = new TextBox { Text = currentComment, Height = 75, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, Margin = new Thickness(0, 0, 0, 12) };
            var save = new Button { Content = "Save", Width = 80, IsDefault = true, Margin = new Thickness(0, 0, 8, 0) };
            var cancel = new Button { Content = "Cancel", Width = 80, IsCancel = true };
            save.Click += (_, _) => dlg.DialogResult = true;

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            buttons.Children.Add(save);
            buttons.Children.Add(cancel);

            var panel = new StackPanel { Margin = new Thickness(18) };
            panel.Children.Add(box);
            panel.Children.Add(buttons);
            dlg.Content = panel;

            return dlg.ShowDialog() == true ? box.Text.Trim() : null;
        }

        // ------------------------------------------------------------
        // Dashboard & Binding
        // ------------------------------------------------------------
        private void RefreshDashboard()
        {
            txtTotalDestinations.Text = _destinations.Count.ToString();
            txtTotalAccommodations.Text = _accommodations.Count.ToString();
            txtTotalBookings.Text = _bookings.Count.ToString();
            txtAvgRating.Text = _ratings.Count == 0 ? "0.0" : _ratings.Average(r => r.Rating).ToString("0.0");

            icFeaturedDestinations.ItemsSource = _destinations.Take(6).ToList();
            dgRecentBookings.ItemsSource = _bookings.OrderByDescending(b => b.CheckIn).Take(5).ToList();
            dgTopRated.ItemsSource = _ratings
                .GroupBy(r => r.Destination)
                .Select(g => new TopRatedRow(g.Key, g.Average(x => x.Rating), g.Count()))
                .OrderByDescending(t => t.Average)
                .Take(5)
                .ToList();
        }

        private void BindGrids()
        {
            dgDestinations.ItemsSource = _destinations;
            dgAccommodations.ItemsSource = _accommodations;
            dgBookings.ItemsSource = _bookings;
            dgRatings.ItemsSource = _ratings;
            RefreshDropdowns();
        }

        private void RefreshDropdowns()
        {
            cmbAccDestination.ItemsSource = _destinations.Select(d => d.Name).ToList();
            var places = _destinations.Select(d => d.Name).Prepend("All locations").ToList();
            cmbRatingDestination.ItemsSource = places;
            if (cmbRatingDestination.SelectedIndex < 0)
                cmbRatingDestination.SelectedIndex = 0;
        }
    }

    public record DestinationRow(int Id, string Name, string Location, string Category,
                             decimal EntranceFee, string Description, string ImageUrl)
    {
        public string[] ImageList => string.IsNullOrWhiteSpace(ImageUrl)
            ? Array.Empty<string>()
            : ImageUrl.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        public string PrimaryImage => ImageList.Length > 0 ? ImageList[0] : "";
    }
    public record AccommodationRow(int Id, string Name, string Destination, string Type, decimal NightlyRate, int Rooms);
    public record BookingRow(int Id, string Guest, string Host, string Destination, string Accommodation,
                             DateTime CheckIn, DateTime CheckOut, string Status, decimal Total);
    public record RatingRow(string Id, string Visitor, string Destination, int Rating, string Comment, DateTime VisitDate)
    {
        public string Stars => new string('★', Rating) + new string('☆', 5 - Rating);
    }
    public record TopRatedRow(string Destination, double Average, int Reviews);
    public record RatingTallyRow(string Label, double Percentage, string Summary);
}