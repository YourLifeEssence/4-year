import numpy as np
import matplotlib.pyplot as plt

steps = [0.01, 0.005]
segments = [
    [0, 1],
    [2, 15],
    [-5, 5]
]

def calculate_grid(_a, _b, _h):
    return np.linspace(_a, _b, int(round((_b - _a) / _h)) + 1)

def numerical_derivative(y, h):
    return (y[1:] - y[:-1]) / h

def f1(x):
    return np.exp(-x ** 2 / 2)

def f2(x):
    return np.sin(3 * x ** 4 / 5) ** 3

def f3(x):
    with np.errstate(divide='ignore', invalid='ignore'):
        return np.cos(x / (x + 1)) ** 2

def f4(x):
    return np.log(x + np.sqrt(4 + x ** 2))

def f5(x):
    return x * np.arctan(2 * x) / (x ** 2 + 4)

def df1(x):
    return -x * np.exp(-x ** 2 / 2)

def df2(x):
    u = 3 * x ** 4 / 5
    return 3 * np.sin(u) ** 2 * np.cos(u) * (12 * x ** 3 / 5)

def df3(x):
    with np.errstate(divide='ignore', invalid='ignore'):
        v = x / (x + 1)
        return -np.sin(2 * v) / (x + 1) ** 2

def df4(x):
    return 1 / np.sqrt(4 + x ** 2)

def df5(x):
    atan = np.arctan(2 * x)
    numerator_derivative = atan + 2 * x / (1 + 4 * x ** 2)
    return (numerator_derivative * (x ** 2 + 4) - 2 * x ** 2 * atan) / (x ** 2 + 4) ** 2

def main():
    names = [
        "f1 = exp(-x^2 / 2)",
        "f2 = sin^3(3x^4 / 5)",
        "f3 = cos^2(x / (x + 1))",
        "f4 = ln(x + sqrt(4 + x^2))",
        "f5 = x * arctg(2x) / (x^2 + 4)"
    ]
    funcs = [f1, f2, f3, f4, f5]
    derivs = [df1, df2, df3, df4, df5]
    colors = ['blue', 'green', 'orange', 'red', 'purple']

    for i in range(len(segments)):
        a = segments[i][0]
        b = segments[i][1]
        for j in range(len(steps)):
            h = steps[j]

            x = calculate_grid(a, b, h)
            x_left = x[:-1]

            fig, axs = plt.subplots(2, 3, figsize=(16, 8))
            fig.suptitle(f"Производные на отрезке [{a}, {b}] (шаг {h})", fontsize=14, fontweight='bold')
            axs = axs.flatten()

            for k in range(5):
                y = funcs[k](x)
                numeric = numerical_derivative(y, h)
                exact = derivs[k](x_left)

                axs[k].plot(x_left, numeric, color=colors[k], linewidth=2, label="численная")
                axs[k].plot(x_left, exact, color='black', linestyle='--', linewidth=1, label="аналитическая")
                axs[k].set_title("y' для " + names[k])
                axs[k].grid(True)
                axs[k].legend()

                if k == 2 and a < -1 < b:
                    axs[k].set_ylim(-20, 20)

            axs[5].axis('off')

            plt.tight_layout()
            plt.show()
main()