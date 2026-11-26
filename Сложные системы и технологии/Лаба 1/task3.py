import numpy as np
import matplotlib.pyplot as plt

h = 0.025
segment = [0, 10]

def calculate_grid(_a, _b, _h):
    return np.linspace(_a, _b, int(round((_b - _a) / _h)) + 1)

def euler_method(f, y0, x, _h):
    y = np.zeros((len(x), len(y0)))
    y[0] = y0
    for n in range(len(x) - 1):
        y[n + 1] = y[n] + _h * f(x[n], y[n])
    return y

# правые части задач Коши
def fa(x, y):
    return np.array([y[0] / 2])

def fb(x, y):
    return np.array([2 * x + 3 * y[0]])

def fc(x, y):
    return np.array([y[1], -y[0]])

def fd(x, y):
    return np.array([y[1], 4 * y[0]])

# точные решения (для сравнения)
def exact_a(x):
    return np.exp(x / 2)

def exact_b(x):
    return -16 / 9 * np.exp(3 * x) - 2 * x / 3 - 2 / 9

def exact_c(x):
    return np.cos(x), -np.sin(x)

def exact_d(x):
    return 3 / 4 * np.exp(2 * x) + 1 / 4 * np.exp(-2 * x), 3 / 2 * np.exp(2 * x) - 1 / 2 * np.exp(-2 * x)

def main():
    a, b = segment
    x = calculate_grid(a, b, h)

    ya = euler_method(fa, [1], x, h)
    yb = euler_method(fb, [-2], x, h)
    yc = euler_method(fc, [1, 0], x, h)
    yd = euler_method(fd, [1, 1], x, h)

    # проверка - печатаем максимальную ошибку метода Эйлера
    print(f"a) макс. ошибка = {np.max(np.abs(ya[:, 0] - exact_a(x))):.2e}")
    print(f"b) макс. ошибка = {np.max(np.abs(yb[:, 0] - exact_b(x))):.2e}")
    print(f"c) макс. ошибка x1 = {np.max(np.abs(yc[:, 0] - exact_c(x)[0])):.2e}")
    print(f"d) макс. ошибка x1 = {np.max(np.abs(yd[:, 0] - exact_d(x)[0])):.2e}")

    fig, axs = plt.subplots(2, 2, figsize=(12, 8))
    fig.suptitle(f"Метод Эйлера на отрезке [{a}, {b}] (шаг {h})", fontsize=14, fontweight='bold')

    axs[0, 0].plot(x, ya[:, 0], color='blue', linewidth=2, label="Эйлер")
    axs[0, 0].plot(x, exact_a(x), color='black', linestyle='--', linewidth=1, label="точное")
    axs[0, 0].set_title("a) y' = y / 2, y(0) = 1")
    axs[0, 0].grid(True)
    axs[0, 0].legend()

    axs[0, 1].plot(x, yb[:, 0], color='green', linewidth=2, label="Эйлер")
    axs[0, 1].plot(x, exact_b(x), color='black', linestyle='--', linewidth=1, label="точное")
    axs[0, 1].set_title("b) y' = 2x + 3y, y(0) = -2")
    axs[0, 1].grid(True)
    axs[0, 1].legend()

    exact_c1, exact_c2 = exact_c(x)
    axs[1, 0].plot(x, yc[:, 0], color='orange', linewidth=2, label="x1 (Эйлер)")
    axs[1, 0].plot(x, yc[:, 1], color='red', linewidth=2, label="x2 (Эйлер)")
    axs[1, 0].plot(x, exact_c1, color='black', linestyle='--', linewidth=1, label="x1, x2 (точное)")
    axs[1, 0].plot(x, exact_c2, color='black', linestyle='--', linewidth=1)
    axs[1, 0].set_title("c) x1' = x2, x2' = -x1, x1(0) = 1, x2(0) = 0")
    axs[1, 0].grid(True)
    axs[1, 0].legend()

    exact_d1, exact_d2 = exact_d(x)
    axs[1, 1].plot(x, yd[:, 0], color='purple', linewidth=2, label="x1 (Эйлер)")
    axs[1, 1].plot(x, yd[:, 1], color='brown', linewidth=2, label="x2 (Эйлер)")
    axs[1, 1].plot(x, exact_d1, color='black', linestyle='--', linewidth=1, label="x1, x2 (точное)")
    axs[1, 1].plot(x, exact_d2, color='black', linestyle='--', linewidth=1)
    axs[1, 1].set_title("d) x1' = x2, x2' = 4x1, x1(0) = 1, x2(0) = 1")
    axs[1, 1].grid(True)
    axs[1, 1].legend()

    plt.tight_layout()
    plt.show()

if __name__ == "__main__":
    main()
