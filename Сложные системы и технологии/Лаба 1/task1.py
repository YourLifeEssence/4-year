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
    for a, b in segments:
        for h in steps:
            x = calculate_grid(a, b, h)

            f1 = np.exp(-x / 2)
            f2 = np.sin(3 * x)
            f3 = np.cos(5 * x)**2
            f4 = series_f4(x, 1e-10)

            # проверка - сравниваем ряд со встроенным cosh и печатаем максимальную ошибку
            print(f"[{a:.2f}, {b:.2f}], шаг {h}: макс. ошибка ряда = {np.max(np.abs(f4 - np.cosh(x))):.2e}")

            fig, axs = plt.subplots(2, 2, figsize=(12, 8))
            fig.suptitle(f"Набор графиков для отрезка [{a:.2f}, {b:.2f}] (шаг {h})", fontsize=14, fontweight='bold')

            axs[0, 0].plot(x, f1, color='blue')
            axs[0, 0].set_title("f1 = exp(-x / 2)")
            axs[0, 0].grid(True)

            axs[0, 1].plot(x, f2, color='green')
            axs[0, 1].set_title("f2 = sin(3 * x)")
            axs[0, 1].grid(True)

            axs[1, 0].plot(x, f3, color='orange')
            axs[1, 0].set_title("f3 = cos^2(5 * x)")
            axs[1, 0].grid(True)

            axs[1, 1].plot(x, f4, color='red')
            axs[1, 1].set_title("f4 = ряд (cosh x)")
            axs[1, 1].grid(True)

            plt.tight_layout()
            plt.show()

if __name__ == "__main__":
    main()