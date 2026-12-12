using System;
using System.Linq;
using System.Reflection;
using Avalonia.Controls;
using Avalonia.Data;

namespace CollectionTracker.Views;

public class DynamicItemEditor : UserControl
{
    public DynamicItemEditor()
    {
        DataContextChanged += (_, _) => RebuildFields();
    }

    private void RebuildFields()
    {
        if (DataContext is null)
        {
            Content = null;
            return;
        }

        var fields = new StackPanel { Spacing = 4 };
        foreach (var property in DataContext.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public)
                     .Where(property => property.CanRead && property.GetIndexParameters().Length == 0))
        {
            fields.Children.Add(CreateField(property));
        }

        Content = fields;
    }

    private static Control CreateField(PropertyInfo property)
    {
        var field = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("140,*"),
            ColumnSpacing = 8
        };
        field.Children.Add(new TextBlock
        {
            Text = property.Name,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        });

        if (property.Name == "ID" || !property.CanWrite)
        {
            var value = new TextBlock();
            value.Bind(TextBlock.TextProperty, new Binding(property.Name) { Mode = BindingMode.OneWay });
            Grid.SetColumn(value, 1);
            field.Children.Add(value);
            return field;
        }

        var binding = new Binding(property.Name) { Mode = BindingMode.TwoWay };
        var propertyType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
        if (propertyType == typeof(bool))
        {
            var checkBox = new CheckBox { IsThreeState = Nullable.GetUnderlyingType(property.PropertyType) is not null };
            checkBox.Bind(CheckBox.IsCheckedProperty, binding);
            Grid.SetColumn(checkBox, 1);
            field.Children.Add(checkBox);
        }
        else
        {
            var textBox = new TextBox { AcceptsReturn = property.Name == "Comment" };
            if (propertyType == typeof(DateTime))
            {
                binding.Converter = new DateTimeToStringConverter();
                binding.ConverterParameter = "yyyy-MM-dd HH:mm:ss";
                textBox.PlaceholderText = "yyyy-MM-dd HH:mm:ss";
            }

            textBox.Bind(TextBox.TextProperty, binding);
            Grid.SetColumn(textBox, 1);
            field.Children.Add(textBox);
        }

        return field;
    }
}
