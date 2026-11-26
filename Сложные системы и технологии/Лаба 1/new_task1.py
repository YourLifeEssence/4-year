import numpy as np
import matplotlib.pyplot as plt

PI_NUMBER = np.pi

steps = [0.01, 0.005, 0.001]
segments = [
    [0, PI_NUMBER / 2],
    [2, 10],
    [-3, 3]
]

def calculate_grid(_a, _b, _h):
    return np.linspace(_a, _b, int(round((_b - _a) / _h)) + 1)

def series_f4(x, eps):
    result = np.zeros_like(x)
    for i in range(len(x)):
        summ = 0
        term = 1.0
        n = 0
        while True:
            new_sum = summ + term
            if abs(new_sum - summ) < eps:
                break
            summ = new_sum
            term *= x[i] ** 2 / ((2 * n + 1) * (2 * n + 2))
            n += 1
            if n == 80:
                break
        result[i] = summ
    return result

def main():
    titles = [
        "f1 = exp(-x / 2)",
        "f2 = sin(3 * x)",
        "f3 = cos^2(5 * x)",
        "f4 = ряд (cosh x)"
    ]
    colors = ['blue', 'green', 'orange', 'red']

    for a, b in segments:
        for h in steps:
            x = calculate_grid(a, b, h)
            x_smooth = np.linspace(a, b, 2000)

            f1 = np.exp(-x / 2)
            f2 = np.sin(3 * x)
            f3 = np.cos(5 * x)**2
            f4 = series_f4(x, 1e-10)

            # ПРОВЕРКА: сравниваем ряд со встроенным cosh и печатаем максимальную ошибку
            print(f"[{a:.2f}, {b:.2f}], шаг {h}: макс. ошибка ряда = {np.max(np.abs(f4 - np.cosh(x))):.2e}")

            grid_values = [f1, f2, f3, f4]
            original_values = [
                np.exp(-x_smooth / 2),
                np.sin(3 * x_smooth),
                np.cos(5 * x_smooth)**2,
                np.cosh(x_smooth)
            ]

            skip = max(1, len(x) // 400)

            fig, axs = plt.subplots(2, 2, figsize=(12, 8))
            fig.suptitle(f"Набор графиков для отрезка [{a:.2f}, {b:.2f}] (шаг {h})", fontsize=14, fontweight='bold')
            axs = axs.flatten()

            for k in range(4):
                axs[k].plot(x_smooth, original_values[k], color=colors[k], linewidth=2, label="исходная функция")
                axs[k].plot(x[::skip], grid_values[k][::skip], 'o', color='black', markersize=3, label="сеточная функция")
                axs[k].set_title(titles[k])
                axs[k].grid(True)
                axs[k].legend()

            plt.tight_layout()
            plt.show()

if __name__ == "__main__":
    main()