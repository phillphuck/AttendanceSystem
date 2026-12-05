
import json
import urllib.request
import urllib.error
import sys

BASE_URL = "http://localhost:5050/api/"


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
            result = response.read().decode("utf-8")
            return json.loads(result) if result else None

    except urllib.error.HTTPError as error:
        print(f"Ошибка {error.code}: {path}")
        print(error.read().decode("utf-8"))
        sys.exit(1)

    except urllib.error.URLError as error:
        print(f"API недоступен: {error.reason}")
        sys.exit(1)


def ensure(path, payload, keys):
    records = request("GET", path)

    for record in records:
        if all(record.get(k) == payload.get(k) for k in keys):
            print(f"[SKIP] {path}: запись уже существует")
            return record["id"]

    record = request("POST", path, payload)
    print(f"[OK] {path}: запись создана")

    return record["id"]


# Учебные группы

groups = {}

for name in ["ИСТ-331", "ИСТ-332"]:
    groups[name] = ensure(
        "studygroups",
        {"name": name},
        ["name"]
    )


# Преподаватели

teachers = {}

for name in [
    "Смирнов Александр Сергеевич",
    "Петрова Елена Викторовна",
    "Волков Дмитрий Андреевич"
]:
    teachers[name] = ensure(
        "teachers",
        {"fullName": name},
        ["fullName"]
    )


# Дисциплины

subjects = {}

for name in [
    "Информационные системы",
    "Программирование",
    "Базы данных"
]:
    subjects[name] = ensure(
        "subjects",
        {"name": name},
        ["name"]
    )


# Студенты и состав групп

students = [
    ("Иванов Иван Иванович", "2026001", "ИСТ-331"),
    ("Петрова Анна Максимовна", "2026002", "ИСТ-331"),
    ("Соколов Артём Олегович", "2026003", "ИСТ-331"),
    ("Кузнецова Мария Андреевна", "2026004", "ИСТ-332"),
    ("Орлов Максим Игоревич", "2026005", "ИСТ-332"),
    ("Морозова Дарья Сергеевна", "2026006", "ИСТ-332")
]

for name, number, group in students:
    student_id = ensure(
        "students",
        {
            "fullName": name,
            "studentNumber": number
        },
        ["studentNumber"]
    )

    ensure(
        "groupmemberships",
        {
            "studentId": student_id,
            "studyGroupId": groups[group],
            "startDate": "2026-09-01",
            "endDate": None,
            "endReason": None
        },
        ["studentId", "studyGroupId", "startDate"]
    )


# Занятия

lessons = [
    (
        "Информационные системы",
        "ИСТ-331",
        "Смирнов Александр Сергеевич",
        "2026-12-02T09:00:00",
        "2026-12-02T10:30:00"
    ),
    (
        "Программирование",
        "ИСТ-331",
        "Петрова Елена Викторовна",
        "2026-12-03T10:45:00",
        "2026-12-03T12:15:00"
    ),
    (
        "Базы данных",
        "ИСТ-332",
        "Волков Дмитрий Андреевич",
        "2026-12-04T09:00:00",
        "2026-12-04T10:30:00"
    ),
    (
        "Информационные системы",
        "ИСТ-332",
        "Смирнов Александр Сергеевич",
        "2026-12-07T09:00:00",
        "2026-12-07T10:30:00"
    )
]

for subject, group, teacher, start, end in lessons:
    ensure(
        "lessons",
        {
            "studyGroupId": groups[group],
            "subjectId": subjects[subject],
            "teacherId": teachers[teacher],
            "startTime": start,
            "endTime": end
        },
        ["studyGroupId", "subjectId", "startTime"]
    )


# Итоговая проверка

print("\nИТОГОВОЕ СОСТОЯНИЕ БАЗЫ ДАННЫХ")
print("-" * 40)

sections = {
    "studygroups": "Учебные группы",
    "teachers": "Преподаватели",
    "subjects": "Дисциплины",
    "students": "Студенты",
    "groupmemberships": "Членство в группах",
    "lessons": "Занятия",
    "attendances": "Отметки посещаемости",
    "teacherreplacements": "Замены преподавателей"
}

for path, title in sections.items():
    records = request("GET", path)
    print(f"{title}: {len(records)}")

print("\nЗаполнение базы завершено успешно.")
