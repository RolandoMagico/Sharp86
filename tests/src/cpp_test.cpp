#include <iostream>
#include <vector>
#include <map>
#include <string>
#include <algorithm>
#include <stdexcept>
#include <memory>
#include <sstream>
#include <iomanip>

struct Shape { virtual ~Shape() = default; virtual double area() const = 0; virtual std::string name() const = 0; };
struct Circle : Shape { double r; Circle(double r) : r(r) {} double area() const override { return 3.14159265358979 * r * r; } std::string name() const override { return "Kreis"; } };
struct Rect : Shape { double w, h; Rect(double w, double h) : w(w), h(h) {} double area() const override { return w * h; } std::string name() const override { return "Rechteck"; } };

int divide(int a, int b) { if (b == 0) throw std::runtime_error("Division durch Null!"); return a / b; }

int main() {
    std::vector<std::unique_ptr<Shape>> shapes;
    shapes.push_back(std::make_unique<Circle>(2.0));
    shapes.push_back(std::make_unique<Rect>(3.0, 4.5));
    for (auto &s : shapes) std::cout << s->name() << ": Flaeche = " << std::fixed << std::setprecision(3) << s->area() << "\n";

    std::map<std::string, int> count;
    std::istringstream text("der hund und der fuchs und der hase");
    std::string w; while (text >> w) count[w]++;
    for (auto &[k, v] : count) std::cout << k << "=" << v << " ";
    std::cout << "\n";

    std::vector<int> v{9, 4, 7, 1, 8};
    std::sort(v.begin(), v.end(), std::greater<int>());
    for (int x : v) std::cout << x << ' ';
    std::cout << std::endl;

    try { std::cout << divide(10, 2) << std::endl; std::cout << divide(1, 0) << std::endl; }
    catch (const std::exception &e) { std::cout << "Ausnahme gefangen: " << e.what() << std::endl; }

    try { std::vector<int> x(3); x.at(10) = 1; }
    catch (const std::out_of_range &e) { std::cout << "out_of_range gefangen" << std::endl; }
    return 0;
}
