#include <cctype>
#include <iostream>
#include <map>
#include <set>
#include <stack>
#include <stdexcept>
#include <string>

struct Node {
    char data;
    Node* left;
    Node* right;

    explicit Node(char value)
        : data(value), left(nullptr), right(nullptr) {
    }
};

class ExpressionTree {
public:
    ExpressionTree() : root_(nullptr) {}
    ~ExpressionTree() { clear(); }

    ExpressionTree(const ExpressionTree&) = delete;
    ExpressionTree& operator=(const ExpressionTree&) = delete;

    void build(const std::string& expression) {
        clear();
        root_ = buildTree(expression);
    }

    void printInorder() const { printInorder(root_); }
    void printPostorder() const { printPostorder(root_); }

    bool empty() const { return root_ == nullptr; }

    double evaluate(const std::map<char, double>& values) const {
        if (!root_) {
            throw std::runtime_error("Tree is empty");
        }
        return evaluate(root_, values);
    }

    std::set<char> variables() const {
        std::set<char> vars;
        collectVariables(root_, vars);
        return vars;
    }

    void clear() {
        destroy(root_);
        root_ = nullptr;
    }

private:
    Node* root_;

    static int priority(char op) {
        switch (op) {
        case '+':
        case '-':
            return 1;
        case '*':
        case '/':
            return 2;
        case '(':
            return 0;
        default:
            return -1;
        }
    }

    static bool isOperand(char c) {
        return std::isalnum(static_cast<unsigned char>(c));
    }

    static Node* buildTree(const std::string& expression) {
        std::stack<char> opStack;
        std::stack<Node*> operandStack;

        auto applyTopOperation = [&]() {
            if (opStack.empty() || operandStack.size() < 2) {
                throw std::runtime_error("Invalid expression: not enough operands or operators");
            }

            char op = opStack.top();
            opStack.pop();

            Node* right = operandStack.top();
            operandStack.pop();

            Node* left = operandStack.top();
            operandStack.pop();

            Node* node = new Node(op);
            node->left = left;
            node->right = right;

            operandStack.push(node);
        };

        for (char c : expression) {
            if (std::isspace(static_cast<unsigned char>(c))) {
                continue;
            }

            if (isOperand(c)) {
                operandStack.push(new Node(c));
            }
            else if (c == '(') {
                opStack.push(c);
            }
            else if (c == ')') {
                while (!opStack.empty() && opStack.top() != '(') {
                    applyTopOperation();
                }

                if (opStack.empty() || opStack.top() != '(') {
                    throw std::runtime_error("Invalid expression: mismatched parentheses");
                }

                opStack.pop();
            }
            else if (c == '+' || c == '-' || c == '*' || c == '/') {
                while (!opStack.empty() &&
                    opStack.top() != '(' &&
                    priority(opStack.top()) >= priority(c)) {
                    applyTopOperation();
                }

                opStack.push(c);
            }
            else {
                throw std::runtime_error(std::string("Invalid character: ") + c);
            }
        }

        while (!opStack.empty()) {
            if (opStack.top() == '(') {
                throw std::runtime_error("Invalid formula: mismatched parentheses");
            }
            applyTopOperation();
        }

        if (operandStack.size() != 1) {
            throw std::runtime_error("Invalid formula: no single tree was built");
        }

        return operandStack.top();
    }

    static void printInorder(const Node* node) {
        if (!node) {
            return;
        }

        bool needParen = (node->left != nullptr || node->right != nullptr);

        if (needParen) std::cout << '(';
        printInorder(node->left);
        std::cout << node->data;
        printInorder(node->right);
        if (needParen) std::cout << ')';
    }

    static void printPostorder(const Node* node) {
        if (!node) {
            return;
        }

        printPostorder(node->left);
        printPostorder(node->right);
        std::cout << node->data << ' ';
    }

    static double evaluate(const Node* node, const std::map<char, double>& values) {
        if (!node->left && !node->right) {
            if (std::isdigit(static_cast<unsigned char>(node->data))) {
                return node->data - '0';
            }
            auto it = values.find(node->data);
            if (it == values.end()) {
                throw std::runtime_error(std::string("No value for variable: ") + node->data);
            }
            return it->second;
        }

        double leftValue = evaluate(node->left, values);
        double rightValue = evaluate(node->right, values);

        switch (node->data) {
        case '+':
            return leftValue + rightValue;
        case '-':
            return leftValue - rightValue;
        case '*':
            return leftValue * rightValue;
        case '/':
            if (rightValue == 0) {
                throw std::runtime_error("Division by zero");
            }
            return leftValue / rightValue;
        }
        throw std::runtime_error("Unknown operator");
    }

    static void collectVariables(const Node* node, std::set<char>& vars) {
        if (!node) {
            return;
        }
        if (!node->left && !node->right &&
            std::isalpha(static_cast<unsigned char>(node->data))) {
            vars.insert(node->data);
        }
        collectVariables(node->left, vars);
        collectVariables(node->right, vars);
    }

    static void destroy(Node* node) {
        if (!node) {
            return;
        }

        destroy(node->left);
        destroy(node->right);
        delete node;
    }
};

int main() {
    std::string expression;

    std::cout << "Enter expression: ";
    std::getline(std::cin, expression);

    try {
        ExpressionTree tree;
        tree.build(expression);

        std::cout << "Tree built.\n";
        std::cout << "Infix notation: ";
        tree.printInorder();
        std::cout << '\n';

        std::cout << "Postfix notation: ";
        tree.printPostorder();
        std::cout << '\n';

        std::map<char, double> values;
        for (char name : tree.variables()) {
            std::cout << "Enter value of " << name << ": ";
            double x;
            if (!(std::cin >> x)) {
                throw std::runtime_error("Invalid number");
            }
            values[name] = x;
        }

        std::cout << "Result: " << tree.evaluate(values) << '\n';
    }
    catch (const std::exception& e) {
        std::cerr << "Error: " << e.what() << '\n';
    }

    return 0;
}
