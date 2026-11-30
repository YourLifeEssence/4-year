#include <algorithm>
#include <cctype>
#include <cmath>
#include <fstream>
#include <functional>
#include <iostream>
#include <iterator>
#include <string>
#include <vector>

#ifdef _WIN32
#include <windows.h>
#endif

using namespace std;

string toLowerUtf8(const string& s) {
    string res;
    res.reserve(s.size());
    for (size_t i = 0; i < s.size(); ++i) {
        unsigned char c = static_cast<unsigned char>(s[i]);
        if (c < 128) {
            res += static_cast<char>(tolower(c));
        } else if (c == 0xD0 && i + 1 < s.size()) {
            unsigned char c2 = static_cast<unsigned char>(s[i + 1]);
            if (c2 >= 0x90 && c2 <= 0x9F) {
                res += static_cast<char>(0xD0);
                res += static_cast<char>(c2 + 0x20);
            } else if (c2 >= 0xA0 && c2 <= 0xAF) {
                res += static_cast<char>(0xD1);
                res += static_cast<char>(c2 - 0x20);
            } else if (c2 == 0x81) {
                res += static_cast<char>(0xD1);
                res += static_cast<char>(0x91);
            } else {
                res += static_cast<char>(c);
                res += static_cast<char>(c2);
            }
            ++i;
        } else {
            res += static_cast<char>(c);
        }
    }
    return res;
}

size_t utf8Length(const string& s) {
    size_t n = 0;
    for (unsigned char c : s)
        if ((c & 0xC0) != 0x80) ++n;
    return n;
}

string padRight(const string& s, size_t width) {
    size_t len = utf8Length(s);
    return len >= width ? s : s + string(width - len, ' ');
}

size_t letterLength(const string& s, size_t i) {
    unsigned char c = static_cast<unsigned char>(s[i]);
    if (c < 128) return isalpha(c) ? 1 : 0;
    if (i + 1 < s.size()) {
        unsigned char c2 = static_cast<unsigned char>(s[i + 1]);
        if (c == 0xD0 && ((c2 >= 0x90 && c2 <= 0xBF) || c2 == 0x81)) return 2;
        if (c == 0xD1 && ((c2 >= 0x80 && c2 <= 0x8F) || c2 == 0x91)) return 2;
    }
    return 0;
}

struct Node {
    string word;
    int count;
    Node* left;
    Node* right;

    explicit Node(const string& w) : word(w), count(1), left(nullptr), right(nullptr) {}
};

class BinaryTree {
public:
    BinaryTree() : root_(nullptr), unique_(0), total_(0) {}
    ~BinaryTree() { clear(); }

    BinaryTree(const BinaryTree&) = delete;
    BinaryTree& operator=(const BinaryTree&) = delete;

    void insert(const string& word) {
        ++total_;
        if (!root_) {
            root_ = new Node(word);
            ++unique_;
            return;
        }
        Node* cur = root_;
        while (true) {
            if (word == cur->word) {
                ++cur->count;
                return;
            }
            if (word < cur->word) {
                if (!cur->left) {
                    cur->left = new Node(word);
                    ++unique_;
                    return;
                }
                cur = cur->left;
            } else {
                if (!cur->right) {
                    cur->right = new Node(word);
                    ++unique_;
                    return;
                }
                cur = cur->right;
            }
        }
    }

    const Node* search(const string& word) const {
        const Node* cur = root_;
        while (cur) {
            if (word == cur->word) return cur;
            cur = (word < cur->word) ? cur->left : cur->right;
        }
        return nullptr;
    }

    void inOrder(const function<void(const Node*)>& visit) const {
        inOrder(root_, visit);
    }

    int height() const { return height(root_); }

    size_t uniqueCount() const { return unique_; }
    size_t totalCount() const { return total_; }
    bool empty() const { return root_ == nullptr; }

    void clear() {
        destroy(root_);
        root_ = nullptr;
        unique_ = total_ = 0;
    }

private:
    Node* root_;
    size_t unique_;
    size_t total_;

    static void inOrder(const Node* n, const function<void(const Node*)>& visit) {
        if (!n) return;
        inOrder(n->left, visit);
        visit(n);
        inOrder(n->right, visit);
    }

    static int height(const Node* n) {
        if (!n) return 0;
        return 1 + max(height(n->left), height(n->right));
    }

    static void destroy(Node* n) {
        if (!n) return;
        destroy(n->left);
        destroy(n->right);
        delete n;
    }
};

bool loadFile(BinaryTree& tree, const string& path) {
    ifstream in(path, ios::binary);
    if (!in) return false;

    string text((istreambuf_iterator<char>(in)), istreambuf_iterator<char>());

    tree.clear();

    string word;
    size_t i = 0;
    while (i < text.size()) {
        size_t len = letterLength(text, i);
        if (len > 0) {
            word.append(text, i, len);
            i += len;
        } else if (text[i] == '-' && !word.empty() && i + 1 < text.size() &&
                   letterLength(text, i + 1) > 0) {
            word += '-';
            ++i;
        } else {
            if (!word.empty()) {
                tree.insert(toLowerUtf8(word));
                word.clear();
            }
            ++i;
        }
    }
    if (!word.empty()) tree.insert(toLowerUtf8(word));
    return true;
}

void printAlphabetical(const BinaryTree& tree, ostream& out) {
    out << padRight("Слово", 25) << padRight("Кол-во", 10) << "Доля, %\n";
    out << string(48, '-') << "\n";
    out.setf(ios::fixed);
    out.precision(2);
    tree.inOrder([&](const Node* n) {
        double share = 100.0 * n->count / tree.totalCount();
        out << padRight(n->word, 25) << padRight(to_string(n->count), 10) << share << "\n";
    });
}

void printTop(const BinaryTree& tree, size_t n, ostream& out) {
    vector<const Node*> nodes;
    tree.inOrder([&](const Node* x) { nodes.push_back(x); });

    sort(nodes.begin(), nodes.end(), [](const Node* a, const Node* b) {
        if (a->count != b->count) return a->count > b->count;
        return a->word < b->word;
    });

    if (n > nodes.size()) n = nodes.size();
    out << "Топ-" << n << " самых частых слов:\n";
    out << padRight("#", 5) << padRight("Слово", 25) << "Кол-во\n";
    out << string(40, '-') << "\n";
    for (size_t i = 0; i < n; ++i) {
        out << padRight(to_string(i + 1), 5) << padRight(nodes[i]->word, 25)
            << nodes[i]->count << "\n";
    }
}

void printSummary(const BinaryTree& tree, ostream& out) {
    const Node* mostFrequent = nullptr;
    const Node* longest = nullptr;
    size_t sumLen = 0;

    tree.inOrder([&](const Node* n) {
        if (!mostFrequent || n->count > mostFrequent->count) mostFrequent = n;
        if (!longest || utf8Length(n->word) > utf8Length(longest->word)) longest = n;
        sumLen += utf8Length(n->word) * n->count;
    });

    out << "Всего слов в тексте:      " << tree.totalCount() << "\n";
    out << "Уникальных слов:          " << tree.uniqueCount() << "\n";
    out << "Высота дерева:            " << tree.height() << "\n";
    int idealHeight = static_cast<int>(ceil(log2(static_cast<double>(tree.uniqueCount()) + 1)));
    out << "Идеальная высота:         " << idealHeight << "\n";
    if (tree.totalCount() > 0) {
        out.setf(ios::fixed);
        out.precision(2);
        out << "Средняя длина слова:      "
            << static_cast<double>(sumLen) / tree.totalCount() << "\n";
    }
    if (mostFrequent)
        out << "Самое частое слово:       \"" << mostFrequent->word << "\" ("
            << mostFrequent->count << " раз)\n";
    if (longest)
        out << "Самое длинное слово:      \"" << longest->word << "\" ("
            << utf8Length(longest->word) << " символов)\n";
}

bool saveReport(const BinaryTree& tree, const string& path) {
    ofstream out(path);
    if (!out) return false;
    out << "=== Общая статистика ===\n";
    printSummary(tree, out);
    out << "\n=== Частотный словарь (по алфавиту) ===\n";
    printAlphabetical(tree, out);
    return true;
}

#ifdef _WIN32
UINT g_inputCodePage = 0;

bool isValidUtf8(const string& s) {
    size_t i = 0;
    while (i < s.size()) {
        unsigned char c = static_cast<unsigned char>(s[i]);
        size_t extra;
        if (c < 0x80) extra = 0;
        else if ((c & 0xE0) == 0xC0) extra = 1;
        else if ((c & 0xF0) == 0xE0) extra = 2;
        else if ((c & 0xF8) == 0xF0) extra = 3;
        else return false;
        if (i + extra >= s.size() && extra > 0) return false;
        for (size_t k = 1; k <= extra; ++k)
            if ((static_cast<unsigned char>(s[i + k]) & 0xC0) != 0x80) return false;
        i += extra + 1;
    }
    return true;
}

string localToUtf8(const string& s) {
    if (s.empty()) return s;
    int wlen = MultiByteToWideChar(g_inputCodePage, 0, s.data(), static_cast<int>(s.size()), nullptr, 0);
    if (wlen <= 0) return s;
    wstring w(wlen, L'\0');
    MultiByteToWideChar(g_inputCodePage, 0, s.data(), static_cast<int>(s.size()), &w[0], wlen);
    int len = WideCharToMultiByte(CP_UTF8, 0, w.data(), wlen, nullptr, 0, nullptr, nullptr);
    if (len <= 0) return s;
    string r(len, '\0');
    WideCharToMultiByte(CP_UTF8, 0, w.data(), wlen, &r[0], len, nullptr, nullptr);
    return r;
}

void setupWindowsConsole() {
    DWORD mode;
    bool realConsole = GetConsoleMode(GetStdHandle(STD_INPUT_HANDLE), &mode) != 0;
    g_inputCodePage = realConsole ? GetConsoleCP() : GetACP();
    if (g_inputCodePage == 0) g_inputCodePage = GetACP();
    SetConsoleCP(CP_UTF8);
    SetConsoleOutputCP(CP_UTF8);
}
#endif

string readLine(const string& prompt) {
    cout << prompt;
    string s;
    getline(cin, s);
#ifdef _WIN32
    if (!isValidUtf8(s)) s = localToUtf8(s);
#endif
    return s;
}

void printMenu() {
    cout << "\n===== Статистика текста на бинарном дереве =====\n"
         << "1. Загрузить текстовый файл\n"
         << "2. Найти слово\n"
         << "3. Все слова по алфавиту\n"
         << "4. Топ-N самых частых слов\n"
         << "5. Общая статистика\n"
         << "6. Сохранить отчёт в файл\n"
         << "0. Выход\n";
}

int main(int argc, char* argv[]) {
#ifdef _WIN32
    setupWindowsConsole();
#endif

    BinaryTree tree;

    if (argc > 1) {
        if (loadFile(tree, argv[1]))
            cout << "Файл \"" << argv[1] << "\" загружен. Слов: " << tree.totalCount()
                 << ", уникальных: " << tree.uniqueCount() << "\n";
        else
            cout << "Не удалось открыть файл \"" << argv[1] << "\"\n";
    }

    while (true) {
        printMenu();
        string choice = readLine("Ваш выбор: ");

        if (choice == "0") {
            break;
        } else if (choice == "1") {
            string path = readLine("Путь к файлу: ");
            if (loadFile(tree, path))
                cout << "Загружено. Слов: " << tree.totalCount()
                     << ", уникальных: " << tree.uniqueCount() << "\n";
            else
                cout << "Ошибка: не удалось открыть файл.\n";
        } else if (choice >= "2" && choice <= "6" && choice.size() == 1) {
            if (tree.empty()) {
                cout << "Дерево пусто. Сначала загрузите файл (пункт 1).\n";
                continue;
            }
            if (choice == "2") {
                string w = toLowerUtf8(readLine("Введите слово: "));
                const Node* n = tree.search(w);
                if (n)
                    cout << "Слово \"" << n->word << "\" найдено, встречается " << n->count
                         << " раз(а).\n";
                else
                    cout << "Слово \"" << w << "\" в тексте не найдено.\n";
            } else if (choice == "3") {
                printAlphabetical(tree, cout);
            } else if (choice == "4") {
                size_t n = 10;
                string s = readLine("Сколько слов показать (по умолчанию 10): ");
                if (!s.empty()) {
                    try {
                        n = static_cast<size_t>(stoul(s));
                    } catch (...) {
                        cout << "Некорректное число, используем 10.\n";
                    }
                }
                printTop(tree, n, cout);
            } else if (choice == "5") {
                printSummary(tree, cout);
            } else if (choice == "6") {
                string path = readLine("Имя файла для отчёта (например, report.txt): ");
                if (saveReport(tree, path))
                    cout << "Отчёт сохранён в \"" << path << "\".\n";
                else
                    cout << "Ошибка записи файла.\n";
            }
        } else {
            cout << "Неизвестный пункт меню.\n";
        }
    }

    return 0;
}
