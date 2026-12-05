
import json
import urllib.request
import urllib.error
import sys

BASE_URL = "http://localhost:5050/api/"
passed = 0
failed = 0


def request(method, path, payload=None):
    body = None

    if payload is not None:
        body = json.dumps(payload, ensure_ascii=False).encode("utf-8")

    req = urllib.request.Request(
        BASE_URL + path,
        data=body,
        headers={"Content-Type": "application/json"},
        method=method
    )

    try:
        with urllib.request.urlopen(req, timeout=15) as response:
            text = response.read().decode("utf-8")
            return response.status, json.loads(text) if text else None

    except urllib.error.HTTPError as error:
        return error.code, error.read().decode("utf-8")

    except urllib.error.URLError as error:
        sys.exit(f"API недоступен: {error.reason}")


def check(name, condition):
    global passed, failed

    if condition:
        passed += 1
        print(f"[OK] {name}")
    else:
        failed += 1
        print(f"[FAIL] {name}")


def expect(name, method, path, payload=None, expected=200):
    status, data = request(method, path, payload)
    check(name, status == expected)

    if status != expected:
        print(f"Ожидалось: {expected}, получено: {status}")
        print(data)
        sys.exit(1)

    return data


def read(path):
    status, data = request("GET", path)

    if status != 200:
        sys.exit(f"Ошибка чтения: {path}: {data}")

    return data


print("ТЕСТИРОВАНИЕ ATTENDANCE SYSTEM")
print("=" * 50)

# 1. Чтение данных

students = read("students")
groups = read("studygroups")
teachers = read("teachers")
subjects = read("subjects")
lessons = read("lessons")
memberships = read("groupmemberships")

check("Загрузка студентов", len(students) >= 6)
check("Загрузка учебных групп", len(groups) >= 2)
check("Загрузка преподавателей", len(teachers) >= 3)
check("Загрузка дисциплин", len(subjects) >= 3)
check("Загрузка занятий", len(lessons) >= 4)

group331 = next(x for x in groups if x["name"] == "ИСТ-331")
group332 = next(x for x in groups if x["name"] == "ИСТ-332")

student_map = {
    x["studentNumber"]: x for x in students
}

teacher_map = {
    x["fullName"]: x for x in teachers
}

lesson1 = next(
    x for x in lessons
    if x["startTime"].startswith("2026-12-02")
    and x["studyGroupId"] == group331["id"]
)

lesson2 = next(
    x for x in lessons
    if x["startTime"].startswith("2026-12-03")
    and x["studyGroupId"] == group331["id"]
)

lesson4 = next(
    x for x in lessons
    if x["startTime"].startswith("2026-12-07")
    and x["studyGroupId"] == group332["id"]
)

# 2. Полный CRUD

temporary = expect(
    "CREATE: создание временной дисциплины",
    "POST",
    "subjects",
    {"name": "Тестовая дисциплина"},
    201
)

temp_id = temporary["id"]

expect(
    "READ: получение дисциплины по ID",
    "GET",
    f"subjects/{temp_id}"
)

expect(
    "UPDATE: изменение дисциплины",
    "PUT",
    f"subjects/{temp_id}",
    {"name": "Изменённая тестовая дисциплина"},
    204
)

updated = read(f"subjects/{temp_id}")

check(
    "Проверка сохранения изменений",
    updated["name"] == "Изменённая тестовая дисциплина"
)

expect(
    "DELETE: удаление временной дисциплины",
    "DELETE",
    f"subjects/{temp_id}",
    expected=204
)

expect(
    "Проверка удаления записи",
    "GET",
    f"subjects/{temp_id}",
    expected=404
)

# 3. Учёт посещаемости

lesson_id = lesson1["id"]

roster = expect(
    "Получение журнала занятия",
    "GET",
    f"lessons/{lesson_id}/roster"
)

check("В журнале три студента", len(roster) == 3)

statuses = [1, 2, 3]

for index, student in enumerate(roster):
    existing = next(
        (
            x for x in read("attendances")
            if x["studentId"] == student["studentId"]
            and x["lessonId"] == lesson_id
        ),
        None
    )

    payload = {
        "studentId": student["studentId"],
        "lessonId": lesson_id,
        "status": statuses[index % 3],
        "comment": "Демонстрационная отметка"
    }

    if existing:
        expect(
            "Изменение отметки посещаемости",
            "PUT",
            f"attendances/{existing['id']}",
            payload,
            204
        )
    else:
        expect(
            "Создание отметки посещаемости",
            "POST",
            "attendances",
            payload,
            201
        )

# 4. Проведение занятия

if read(f"lessons/{lesson_id}")["status"] == 0:
    expect(
        "Регистрация проведения занятия",
        "POST",
        f"lessons/{lesson_id}/conduct",
        expected=204
    )

check(
    "Статус занятия: проведено",
    read(f"lessons/{lesson_id}")["status"] == 1
)

# 5. Отмена и восстановление

lesson2_id = lesson2["id"]

expect(
    "Отмена занятия",
    "POST",
    f"lessons/{lesson2_id}/cancel",
    expected=204
)

check(
    "Статус занятия: отменено",
    read(f"lessons/{lesson2_id}")["status"] == 2
)

expect(
    "Восстановление занятия",
    "POST",
    f"lessons/{lesson2_id}/restore",
    expected=204
)

check(
    "Статус занятия: запланировано",
    read(f"lessons/{lesson2_id}")["status"] == 0
)

# 6. Замена преподавателей

lesson4_id = lesson4["id"]

for name in [
    "Петрова Елена Викторовна",
    "Волков Дмитрий Андреевич"
]:
    expect(
        f"Назначение замены: {name}",
        "POST",
        "teacherreplacements/assign",
        {
            "lessonId": lesson4_id,
            "replacementTeacherId": teacher_map[name]["id"],
            "reason": "Демонстрационная замена преподавателя"
        },
        201
    )

replacements = [
    x for x in read("teacherreplacements")
    if x["lessonId"] == lesson4_id
]

check(
    "Сохранение истории замен",
    len(replacements) >= 2
)

check(
    "Только одна действующая замена",
    sum(x["isActive"] for x in replacements) == 1
)

# 7. Исключение студента

student = student_map["2026006"]

membership = next(
    x for x in memberships
    if x["studentId"] == student["id"]
    and x["studyGroupId"] == group332["id"]
)

if membership["endDate"] is None:
    expect(
        "Исключение студента из группы",
        "PUT",
        f"groupmemberships/{membership['id']}",
        {
            "studentId": student["id"],
            "studyGroupId": group332["id"],
            "startDate": membership["startDate"],
            "endDate": "2026-12-05",
            "endReason": "Перевод в другой вуз"
        },
        204
    )

check(
    "История исключённого студента сохранена",
    read(f"students/{student['id']}")["id"] == student["id"]
)

check(
    "Дата исключения сохранена",
    read(f"groupmemberships/{membership['id']}")["endDate"]
    == "2026-12-05"
)

# 8. Перевод студента

student = student_map["2026003"]

membership = next(
    x for x in memberships
    if x["studentId"] == student["id"]
    and x["studyGroupId"] == group331["id"]
)

if membership["endDate"] is None:
    expect(
        "Перевод студента в ИСТ-332",
        "POST",
        f"groupmemberships/{membership['id']}/transfer",
        {
            "studyGroupId": group332["id"],
            "date": "2026-12-05"
        },
        200
    )

history = [
    x for x in read("groupmemberships")
    if x["studentId"] == student["id"]
]

check("История членства сохранена", len(history) >= 2)

check(
    "Студент включён в ИСТ-332",
    any(
        x["studyGroupId"] == group332["id"]
        and x["endDate"] is None
        for x in history
    )
)

# 9. Защита исторической информации

expect(
    "Запрет физического удаления студента",
    "DELETE",
    f"students/{student['id']}",
    expected=409
)

expect(
    "Запрет удаления проведённого занятия",
    "DELETE",
    f"lessons/{lesson_id}",
    expected=409
)

historical_roster = read(f"lessons/{lesson_id}/roster")

check(
    "Исторический состав группы сохранён",
    len(historical_roster) == 3
)

check(
    "Историческая посещаемость сохранена",
    len([
        x for x in read("attendances")
        if x["lessonId"] == lesson_id
    ]) == 3
)

# Итоги

print("\n" + "=" * 50)
print("РЕЗУЛЬТАТЫ ТЕСТИРОВАНИЯ")
print(f"Успешных проверок: {passed}")
print(f"Неуспешных проверок: {failed}")
print(f"Всего проверок: {passed + failed}")

if failed == 0:
    print("ВСЕ ВЫПОЛНЕННЫЕ ПРОВЕРКИ ПРОЙДЕНЫ")
else:
    print("ТРЕБУЕТСЯ ИСПРАВЛЕНИЕ ОШИБОК")
    sys.exit(1)
