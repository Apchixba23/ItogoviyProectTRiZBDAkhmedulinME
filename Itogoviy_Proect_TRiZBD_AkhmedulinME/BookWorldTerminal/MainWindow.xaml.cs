using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace BookWorldTerminal
{
    public partial class MainWindow : Window
    {
        private List<Product> _allProducts = new();

        public MainWindow()
        {
            InitializeComponent();
            SetupRole();
            LoadData();
        }

        private void SetupRole()
        {
            var user = AppSession.CurrentUser;
            UserInfoText.Text = user != null ? $"{user.FullName} ({user.RoleName})" : "Гость";

            if (user != null && (user.RoleID == 1 || user.RoleID == 2))
            {
                OrdersBtn.Visibility = Visibility.Visible;
            }
            UpdateCartButton();
        }

        private void UpdateCartButton()
        {
            int count = AppSession.Cart.Sum(x => x.Quantity);
            CartBtn.Content = $"Корзина ({count})";
            CartBtn.Visibility = count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        public void LoadData()
        {
            try
            {
                _allProducts = DbHelper.GetProducts();
                ManufacturerBox.ItemsSource = DbHelper.GetManufacturers();
                ManufacturerBox.SelectedIndex = 0;
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки товаров: " + ex.Message);
            }
        }

        private void Filter_Changed(object sender, EventArgs e) => ApplyFilters();

        private void ApplyFilters()
        {
            if (_allProducts == null || ProductsList == null) return;

            IEnumerable<Product> query = _allProducts;

            string search = SearchBox.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p =>
                    p.ProductName.ToLower().Contains(search) ||
                    p.Author.ToLower().Contains(search) ||
                    p.Article.ToLower().Contains(search) ||
                    p.Description.ToLower().Contains(search));
            }

            if (ManufacturerBox.SelectedItem is string man && man != "Все производители")
            {
                query = query.Where(p => p.ManufacturerName == man);
            }

            if (decimal.TryParse(MinPriceBox.Text, out decimal minP))
                query = query.Where(p => p.FinalPrice >= minP);

            if (decimal.TryParse(MaxPriceBox.Text, out decimal maxP))
                query = query.Where(p => p.FinalPrice <= maxP);

            query = SortBox.SelectedIndex switch
            {
                1 => query.OrderBy(p => p.FinalPrice),
                2 => query.OrderByDescending(p => p.FinalPrice),
                3 => query.OrderByDescending(p => p.StockQuantity),
                _ => query
            };

            var result = query.ToList();
            ProductsList.ItemsSource = result;
            CountText.Text = $"Показано товаров: {result.Count} из {_allProducts.Count}";
        }

        private void ResetFilters_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Clear();
            MinPriceBox.Clear();
            MaxPriceBox.Clear();
            ManufacturerBox.SelectedIndex = 0;
            SortBox.SelectedIndex = 0;
            ApplyFilters();
        }

        private void AddToCart_Click(object sender, RoutedEventArgs e)
        {
            if (ProductsList.SelectedItem is Product p)
            {
                AppSession.AddToCart(p);
                UpdateCartButton();
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is Product p)
            {
                AppSession.AddToCart(p);
                UpdateCartButton();
            }
        }

        private void Cart_Click(object sender, RoutedEventArgs e)
        {
            var win = new CartWindow { Owner = this };
            win.ShowDialog();
            UpdateCartButton();
            LoadData();
        }

        private void Orders_Click(object sender, RoutedEventArgs e)
        {
            var win = new OrdersWindow { Owner = this };
            win.ShowDialog();
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            AppSession.CurrentUser = null;
            AppSession.Cart.Clear();
            new LoginWindow().Show();
            Close();
        }
    }
}
