using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace CalculatorStudio;

public partial class MainWindow : Window
{
    private readonly CultureInfo _culture = CultureInfo.CurrentCulture;
    private string _input = "0";
    private decimal? _accumulator;
    private string? _pendingOperator;
    private string? _lastOperator;
    private decimal? _lastOperand;
    private bool _isNewInput = true;
    private bool _hasError;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => Keyboard.Focus(this);
        UpdateDisplay();
    }

    private string DecimalSeparator => _culture.NumberFormat.NumberDecimalSeparator;

    private decimal CurrentValue
    {
        get => decimal.TryParse(_input, NumberStyles.Number, _culture, out var value) ? value : 0m;
        set => _input = FormatNumber(value);
    }

    private void CommandButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string command }) ExecuteCommand(command);
    }

    private void ExecuteCommand(string command)
    {
        if (_hasError && command is not "Clear") ClearAll();

        if (command.Length == 1 && char.IsDigit(command[0]))
        {
            EnterDigit(command);
            return;
        }

        switch (command)
        {
            case "Decimal": EnterDecimal(); break;
            case "+":
            case "-":
            case "*":
            case "/": SetOperator(command); break;
            case "Equals": CalculateEquals(); break;
            case "ToggleSign": ToggleSign(); break;
            case "Percent": ApplyPercent(); break;
            case "Backspace": Backspace(); break;
            case "Clear": ClearAll(); break;
        }
    }

    private void EnterDigit(string digit)
    {
        if (_isNewInput || _input == "0")
        {
            _input = digit;
            _isNewInput = false;
        }
        else if (_input.Count(char.IsDigit) < 16)
        {
            _input += digit;
        }

        UpdateDisplay();
    }

    private void EnterDecimal()
    {
        if (_isNewInput)
        {
            _input = "0" + DecimalSeparator;
            _isNewInput = false;
        }
        else if (!_input.Contains(DecimalSeparator, StringComparison.Ordinal))
        {
            _input += DecimalSeparator;
        }

        UpdateDisplay();
    }

    private void SetOperator(string operation)
    {
        if (_pendingOperator is not null && _accumulator.HasValue && !_isNewInput)
        {
            if (!TryCalculate(_accumulator.Value, CurrentValue, _pendingOperator, out var result)) return;
            CurrentValue = result;
        }

        _accumulator = CurrentValue;
        _pendingOperator = operation;
        _lastOperator = null;
        _lastOperand = null;
        _isNewInput = true;
        ExpressionText.Text = $"{FormatNumber(_accumulator.Value)} {OperatorSymbol(operation)}";
        UpdateDisplay();
    }

    private void CalculateEquals()
    {
        string? operation;
        decimal left;
        decimal right;

        if (_pendingOperator is not null && _accumulator.HasValue)
        {
            operation = _pendingOperator;
            left = _accumulator.Value;
            right = CurrentValue;
            _lastOperator = operation;
            _lastOperand = right;
        }
        else if (_lastOperator is not null && _lastOperand.HasValue)
        {
            operation = _lastOperator;
            left = CurrentValue;
            right = _lastOperand.Value;
        }
        else return;

        if (!TryCalculate(left, right, operation, out var result)) return;

        ExpressionText.Text = $"{FormatNumber(left)} {OperatorSymbol(operation)} {FormatNumber(right)} =";
        CurrentValue = result;
        _accumulator = null;
        _pendingOperator = null;
        _isNewInput = true;
        UpdateDisplay();
    }

    private bool TryCalculate(decimal left, decimal right, string operation, out decimal result)
    {
        result = 0m;
        try
        {
            result = operation switch
            {
                "+" => left + right,
                "-" => left - right,
                "*" => left * right,
                "/" when right != 0m => left / right,
                "/" => throw new DivideByZeroException(),
                _ => right
            };
            return true;
        }
        catch (DivideByZeroException)
        {
            ShowError("Деление на ноль невозможно");
            return false;
        }
        catch (OverflowException)
        {
            ShowError("Слишком большое число");
            return false;
        }
    }

    private void ApplyPercent()
    {
        var source = CurrentValue;
        decimal result;

        if (_accumulator.HasValue && _pendingOperator is "+" or "-")
        {
            result = _accumulator.Value * source / 100m;
        }
        else
        {
            result = source / 100m;
        }

        ExpressionText.Text = $"{FormatNumber(source)}%";
        CurrentValue = result;
        _isNewInput = true;
        UpdateDisplay();
    }

    private void ToggleSign()
    {
        if (CurrentValue != 0m) CurrentValue = -CurrentValue;
        UpdateDisplay();
    }

    private void Backspace()
    {
        if (_isNewInput || _input.Length <= 1)
        {
            _input = "0";
            _isNewInput = true;
        }
        else
        {
            _input = _input[..^1];
            if (_input is "" or "-") _input = "0";
        }
        UpdateDisplay();
    }

    private void ClearAll()
    {
        _input = "0";
        _accumulator = null;
        _pendingOperator = null;
        _lastOperator = null;
        _lastOperand = null;
        _isNewInput = true;
        _hasError = false;
        ExpressionText.Text = "";
        UpdateDisplay();
    }

    private void ShowError(string message)
    {
        _hasError = true;
        DisplayText.Text = "Ошибка";
        ExpressionText.Text = message;
        _accumulator = null;
        _pendingOperator = null;
        _isNewInput = true;
    }

    private void UpdateDisplay()
    {
        if (!_hasError) DisplayText.Text = _input;
    }

    private string FormatNumber(decimal value)
    {
        var absolute = Math.Abs(value);
        if (absolute != 0m && (absolute >= 1_000_000_000_000_000m || absolute < 0.000000000001m))
        {
            return value.ToString("0.###############E+0", _culture);
        }

        return value.ToString("0.############################", _culture);
    }

    private static string OperatorSymbol(string operation) => operation switch
    {
        "*" => "×",
        "/" => "÷",
        "-" => "−",
        _ => operation
    };

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        var command = e.Key switch
        {
            >= Key.D0 and <= Key.D9 => ((int)e.Key - (int)Key.D0).ToString(CultureInfo.InvariantCulture),
            >= Key.NumPad0 and <= Key.NumPad9 => ((int)e.Key - (int)Key.NumPad0).ToString(CultureInfo.InvariantCulture),
            Key.Decimal or Key.OemComma or Key.OemPeriod => "Decimal",
            Key.Add => "+",
            Key.Subtract or Key.OemMinus => "-",
            Key.Multiply => "*",
            Key.Divide or Key.Oem2 => "/",
            Key.Enter or Key.Return => "Equals",
            Key.Back => "Backspace",
            Key.Delete => "Clear",
            Key.Escape => "Clear",
            Key.F9 => "ToggleSign",
            _ => null
        };

        if (e.Key == Key.OemPlus)
        {
            command = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? "+" : "Equals";
        }
        else if (e.Key == Key.D5 && Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            command = "Percent";
        }

        if (command is not null)
        {
            ExecuteCommand(command);
            e.Handled = true;
        }
    }
}
