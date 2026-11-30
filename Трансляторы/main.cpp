#include <iostream>
#include <string>
#include <cstring>
#include <stdexcept>

enum class Types {
    INT,
    DOUBLE,
    STRING,
    BOOLEAN
};

union Value {
    char* stringValue;
    double doubleValue;
    int intValue;
    bool boolValue;
};

class Var {
private:
    std::string name;
    Value data{};
    Types type;

public:
    Var()
    : name(""), type(Types::INT), data{} {
        data.intValue = 0;
    }

    Var(std::string _name, bool value)
    : name(_name), type(Types::BOOLEAN) {
        data.boolValue = value;
    }

    Var(std::string _name, int value)
    : name(_name), type(Types::INT) {
        data.intValue = value;
    }

    Var(std::string _name, double _value)
    : name(_name), type(Types::DOUBLE) {
        data.doubleValue = _value;
    }

    Var(std::string _name, const char* value)
    : name(_name), type(Types::STRING) {
        if (value == nullptr) {
            throw std::invalid_argument("Null string pointer");
        }

        size_t size = std::strlen(value);
        data.stringValue = new char[size + 1];
        std::strcpy(data.stringValue, value);
    }

    Var(std::string _name, Value _data, Types _type)
        : name(_name), type(_type) {
        switch (type) {
            case Types::INT:
                data.intValue = _data.intValue;
                return;

            case Types::DOUBLE:
                data.doubleValue = _data.doubleValue;
                return;

            case Types::STRING: {
                if (_data.stringValue == nullptr) {
                    throw std::invalid_argument("Null string pointer");
                }

                size_t size = std::strlen(_data.stringValue);
                data.stringValue = new char[size + 1];
                std::strcpy(data.stringValue, _data.stringValue);
                return;
            }

            case Types::BOOLEAN:
                data.boolValue = _data.boolValue;
                return;

            default:
                throw std::invalid_argument("Unknown variable type");
        }
    }

    Var(const Var& other)
        : name(other.name), data{}, type(other.type) {
        switch (type) {
            case Types::INT:
                data.intValue = other.data.intValue;
                return;

            case Types::DOUBLE:
                data.doubleValue = other.data.doubleValue;
                return;

            case Types::STRING: {
                if (other.data.stringValue == nullptr) {
                    throw std::invalid_argument("Null string pointer");
                }

                size_t size = std::strlen(other.data.stringValue);
                data.stringValue = new char[size + 1];
                std::strcpy(data.stringValue, other.data.stringValue);
                return;
            }

            case Types::BOOLEAN:
                data.boolValue = other.data.boolValue;
                return;

            default:
                throw std::invalid_argument("Unknown variable type");
        }
    }

    Var& operator=(const Var& other) {
        if (this == &other) {
            return *this;
        }

        Value newData{};

        switch (other.type) {
            case Types::INT:
                newData.intValue = other.data.intValue;
                break;

            case Types::DOUBLE:
                newData.doubleValue = other.data.doubleValue;
                break;

            case Types::BOOLEAN:
                newData.boolValue = other.data.boolValue;
                break;

            case Types::STRING: {
                if (other.data.stringValue == nullptr) {
                    throw std::invalid_argument("Null string pointer");
                }

                size_t size = std::strlen(other.data.stringValue);
                newData.stringValue = new char[size + 1];
                std::strcpy(newData.stringValue, other.data.stringValue);
                break;
            }

            default:
                throw std::invalid_argument("Unknown variable type");
        }

        if (type == Types::STRING) {
            delete[] data.stringValue;
        }

        data = newData;
        type = other.type;
        name = other.name;

        return *this;
    }

    ~Var() {
        if (type == Types::STRING) {
            delete[] data.stringValue;
        }
    }

    const std::string& getName() const {
        return name;
    }

    Value getValue() const {
        return data;
    }

    Types getType() const {
        return type;
    }

    void printValue() const {
        switch (type) {
            case Types::INT:
                std::cout << data.intValue;
                break;

            case Types::DOUBLE:
                std::cout << data.doubleValue;
                break;

            case Types::STRING:
                std::cout << data.stringValue;
                break;

            case Types::BOOLEAN:
                std::cout << std::boolalpha << data.boolValue;
                break;
        }
    }

    void printType() const {
        switch (type) {
            case Types::INT:
                std::cout << "INT";
                break;
            case Types::DOUBLE:
                std::cout << "DOUBLE";
                break;
            case Types::STRING:
                std::cout << "STRING";
                break;
            case Types::BOOLEAN:
                std::cout << "BOOLEAN";
                break;
        }
    }
};


class ArrayVars {
private:
    size_t capacity = 0;
    size_t size = 0;
    Var* array = nullptr;

    void resize() {
        size_t newCapacity = (capacity == 0) ? 4 : capacity * 2;

        Var* newArray = new Var[newCapacity];
        for (size_t i = 0; i < size; i++) {
            newArray[i] = array[i];
        }
        delete[] array;

        array = newArray;
        capacity = newCapacity;
    }
public:
    ArrayVars() = default;

    ArrayVars(size_t _capacity) : array(nullptr), capacity(_capacity) {
        if (capacity) array = new Var[capacity];
    }

    ArrayVars(const ArrayVars& other) : array(nullptr), capacity(0), size(0) {
        size = other.size;
        capacity = other.capacity;
        if (capacity) array = new Var[capacity];
        for (size_t i = 0; i < size; i++) {
            array[i] = other.array[i];
        }
    }

    ArrayVars& operator=(const ArrayVars& other) {
        if (this == &other) {
            return *this;
        }
        delete[] array;
        capacity = other.capacity;
        size = other.size;
        if (capacity) {
            array = new Var[capacity];
        }
        for (size_t i = 0; i < size; i++) {
            array[i] = other.array[i];
        }
        return *this;
    }

    ~ArrayVars() {
        delete[] array;
    }

    bool add(const Var& var) {
        int result = findInsertPosition(var.getName());

        if (result == -1)
            return false;

        if (size == capacity)
            resize();

        for (int i = static_cast<int>(size); i > result; i--) {
            array[i] = array[i - 1];
        }
        array[result] = var;
        size++;

        return true;
    }

    const Var read(const std::string& _name) const {
        int index = findIndex(_name);


        if (index == -1)
            return Var{};

        return array[index];
    }

    bool update(const Var& var) {
        int index = findIndex(var.getName());

        if (index == -1)
            return false;

        array[index] = var;

        return true;
    }

    bool del(const std::string& _name){
        int index = findIndex(_name);

        if (index == -1)
            return false;

        for (int i = index; i < static_cast<int>(size) - 1; ++i) {
            array[i] = array[i + 1];
        }
        size--;
        return true;
    }

    int findInsertPosition(const std::string& name) {
        if (size == 0) return 0;
        int left = 0, right = size - 1;
        int mid = 0;
        while (left <= right) {
            mid = (left + right) / 2;
            if (array[mid].getName() == name) return -1;

            if (array[mid].getName() < name) left = mid + 1;
            else if (array[mid].getName() > name) right = mid - 1;
        }
        return left;
    }

    int findIndex(const std::string& name) const {
        if (size == 0) return -1;

        int left = 0, right = size - 1;
        int mid = 0;
        while (left <= right) {
            mid = (left + right) / 2;
            if (array[mid].getName() == name) return mid;

            if (array[mid].getName() < name) left = mid + 1;
            else if (array[mid].getName() > name) right = mid - 1;
        }
        return -1;
    }

};

int main(){












    // Value val;
    // val.boolValue = true;
    // val.stringValue = "vladimir";
    //
    // Var variable1("data", "AHAHAHAHA");
    // Var variable2("data", val, Types::BOOLEAN);
    // Var variable3("data", val, Types::BOOLEAN);
    //
    // ArrayVars vars;
    // std::cout << vars.add(variable1) << std::endl;
    // std::cout << vars.add(variable2) << std::endl;
    // std::cout << vars.add(variable3) << std::endl;


    return 0;
}