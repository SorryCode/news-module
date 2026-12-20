#!/usr/bin/env python3
"""Перевіряє результати JMeter (results.jtl, CSV) за критеріями ТУ:
середній час відповіді <= 300 мс, частка помилок < 1 %.

Використання: python3 tests/jmeter/check-results.py results.jtl
"""
import csv
import sys


def main(path: str) -> int:
    elapsed, failed, total = 0, 0, 0
    with open(path, newline="", encoding="utf-8") as f:
        for row in csv.DictReader(f):
            total += 1
            elapsed += int(row["elapsed"])
            if row["success"].lower() != "true":
                failed += 1
    if total == 0:
        print("Файл не містить вибірок.")
        return 2
    avg = elapsed / total
    err = 100 * failed / total
    print(f"Запитів: {total}; середній час: {avg:.1f} мс; помилок: {failed} ({err:.2f} %)")
    ok = avg <= 300 and err < 1
    print("РЕЗУЛЬТАТ:", "ВИКОНАНО" if ok else "НЕ ВИКОНАНО", "(критерії: <= 300 мс, < 1 % помилок)")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1] if len(sys.argv) > 1 else "results.jtl"))
