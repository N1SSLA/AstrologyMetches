from database import Base, engine, SessionLocal, AspectInterpretation, AspectTemplate, CityCache


def seed_data():
    Base.metadata.create_all(bind=engine)
    db = SessionLocal()

    # Резервные шаблоны по типу аспекта
    templates = [
        AspectTemplate(
            aspect="conjunction",
            template_text="Мощное слияние энергий: {p1} и {p2} усиливают друг друга. Вы мгновенно чувствуете эту связь."
        ),
        AspectTemplate(
            aspect="trine",
            template_text="Естественная гармония: {p1} и {p2} легко дополняют друг друга без лишних усилий."
        ),
        AspectTemplate(
            aspect="sextile",
            template_text="Точка интереса и взаимной поддержки: {p1} приятно вдохновляет {p2}."
        ),
        AspectTemplate(
            aspect="square",
            template_text="Искры и динамика: {p1} и {p2} бросают друг другу вызов. Скучно не будет, но важно уметь уступать."
        ),
        AspectTemplate(
            aspect="opposition",
            template_text="Притяжение противоположностей: {p1} и {p2} смотрят на мир с разных сторон, но именно это вас притягивает."
        ),
    ]

    # Авторские трактовки для 6 пар ядра отношений
    specials = [
        # 1. Солнце — Луна (взаимопонимание и ощущение родной души)
        AspectInterpretation(
            planet_1="Sun", planet_2="Moon", aspect="conjunction",
            title="Солнце — Соединение — Луна",
            description="Глубокое родство душ: вы чувствуете друг друга на интуитивном уровне — классический аспект крепких пар."
        ),
        AspectInterpretation(
            planet_1="Sun", planet_2="Moon", aspect="trine",
            title="Солнце — Трин — Луна",
            description="Вам очень уютно и спокойно вдвоём, словно вы знакомы всю жизнь и понимаете друг друга с полуслова."
        ),
        AspectInterpretation(
            planet_1="Sun", planet_2="Moon", aspect="sextile",
            title="Солнце — Секстиль — Луна",
            description="Лёгкая и тёплая поддержка: вы естественно вдохновляете и успокаиваете друг друга."
        ),
        AspectInterpretation(
            planet_1="Sun", planet_2="Moon", aspect="square",
            title="Солнце — Квадрат — Луна",
            description="Разный взгляд на комфорт и цели: сильное притяжение, но важно бережно относиться к чувствам партнёра."
        ),
        AspectInterpretation(
            planet_1="Sun", planet_2="Moon", aspect="opposition",
            title="Солнце — Оппозиция — Луна",
            description="Магнетизм противоположностей: вы очень разные по темпераменту, но идеально дополняете друг друга."
        ),

        # 2. Венера — Марс (романтика, страсть и физическое притяжение)
        AspectInterpretation(
            planet_1="Venus", planet_2="Mars", aspect="conjunction",
            title="Венера — Соединение — Марс",
            description="Сильное физическое притяжение и моментальная химия с первой встречи."
        ),
        AspectInterpretation(
            planet_1="Venus", planet_2="Mars", aspect="trine",
            title="Венера — Трин — Марс",
            description="Идеальный баланс романтики и страсти — вам легко дарить друг другу тепло и внимание."
        ),
        AspectInterpretation(
            planet_1="Venus", planet_2="Mars", aspect="sextile",
            title="Венера — Секстиль — Марс",
            description="Лёгкий флирт, игривость и взаимная симпатия, которая быстро перерастает в увлечение."
        ),
        AspectInterpretation(
            planet_1="Venus", planet_2="Mars", aspect="square",
            title="Венера — Квадрат — Марс",
            description="Взрывная страсть: между вами много огня и искр, но возможны эмоциональные споры на ровном месте."
        ),
        AspectInterpretation(
            planet_1="Venus", planet_2="Mars", aspect="opposition",
            title="Венера — Оппозиция — Марс",
            description="Яркая сексуальная полярность: вас тянет друг к другу как магнитом, несмотря на разный темперамент."
        ),

        # 3. Луна — Луна (быт и эмоциональный комфорт)
        AspectInterpretation(
            planet_1="Moon", planet_2="Moon", aspect="conjunction",
            title="Луна — Соединение — Луна",
            description="Одинаковые бытовые привычки и эмоциональные реакции — вам максимально комфортно жить под одной крышей."
        ),
        AspectInterpretation(
            planet_1="Moon", planet_2="Moon", aspect="trine",
            title="Луна — Трин — Луна",
            description="Единый эмоциональный ритм: вы без лишних слов чувствуете настроение и потребности партнёра."
        ),
        AspectInterpretation(
            planet_1="Moon", planet_2="Moon", aspect="sextile",
            title="Луна — Секстиль — Луна",
            description="Тёплая бытовая совместимость: вам легко договариваться о домашних делах и отдыхе."
        ),
        AspectInterpretation(
            planet_1="Moon", planet_2="Moon", aspect="square",
            title="Луна — Квадрат — Луна",
            description="Разные привычки в быту и отдыхе: одному хочется тишины, другому — движения, нужен баланс."
        ),
        AspectInterpretation(
            planet_1="Moon", planet_2="Moon", aspect="opposition",
            title="Луна — Оппозиция — Луна",
            description="Разный эмоциональный подход к жизни: вы учите друг друга по-новому смотреть на дом и заботу."
        ),

        # 4. Меркурий — Меркурий (общение на одной волне)
        AspectInterpretation(
            planet_1="Mercury", planet_2="Mercury", aspect="conjunction",
            title="Меркурий — Соединение — Меркурий",
            description="Полное совпадение мыслей и чувства юмора — вы буквально заканчиваете фразы друг за друга."
        ),
        AspectInterpretation(
            planet_1="Mercury", planet_2="Mercury", aspect="trine",
            title="Меркурий — Трин — Меркурий",
            description="Вы на одной интеллектуальной волне: легко болтать обо всём до утра без неловких пауз."
        ),
        AspectInterpretation(
            planet_1="Mercury", planet_2="Mercury", aspect="sextile",
            title="Меркурий — Секстиль — Меркурий",
            description="Живой и увлекательный диалог: вам всегда есть что обсудить и чем поделиться."
        ),
        AspectInterpretation(
            planet_1="Mercury", planet_2="Mercury", aspect="square",
            title="Меркурий — Квадрат — Меркурий",
            description="Горячие дискуссии: вы по-разному строите логику, поэтому в спорах важно слушать аргументы партнёра."
        ),
        AspectInterpretation(
            planet_1="Mercury", planet_2="Mercury", aspect="opposition",
            title="Меркурий — Оппозиция — Меркурий",
            description="Разный стиль общения: один опирается на детали, другой видит картину целиком — вместе вы находите истину."
        ),

        # 5. Меркурий — Солнце (понимание идей и взглядов)
        AspectInterpretation(
            planet_1="Mercury", planet_2="Sun", aspect="conjunction",
            title="Меркурий — Соединение — Солнце",
            description="Слова одного попадают точно в цель для другого — вы легко понимаете идеи и ценности партнёра."
        ),
        AspectInterpretation(
            planet_1="Mercury", planet_2="Sun", aspect="trine",
            title="Меркурий — Трин — Солнце",
            description="Лёгкий обмен идеями и взаимное уважение к мнению друг друга в любом разговоре."
        ),
        AspectInterpretation(
            planet_1="Mercury", planet_2="Sun", aspect="sextile",
            title="Меркурий — Секстиль — Солнце",
            description="Вы умеете поддержать и вдохновить партнёра нужным советом в нужный момент."
        ),
        AspectInterpretation(
            planet_1="Mercury", planet_2="Sun", aspect="square",
            title="Меркурий — Квадрат — Солнце",
            description="Разные точки зрения на привычные вещи — ваши разговоры часто переходят в оживлённые дебаты."
        ),
        AspectInterpretation(
            planet_1="Mercury", planet_2="Sun", aspect="opposition",
            title="Меркурий — Оппозиция — Солнце",
            description="Полярные взгляды на жизнь: вы помогаете друг другу увидеть ситуацию с неожиданной стороны."
        ),

        # 6. Меркурий — Луна (умение обсуждать чувства и договариваться)
        AspectInterpretation(
            planet_1="Mercury", planet_2="Moon", aspect="conjunction",
            title="Меркурий — Соединение — Луна",
            description="Вам легко говорить о чувствах: эмоции одного сразу находят отклик и понимание у другого."
        ),
        AspectInterpretation(
            planet_1="Mercury", planet_2="Moon", aspect="trine",
            title="Меркурий — Трин — Луна",
            description="Душевные и доверительные беседы: вы умеете бережно проговаривать любые переживания."
        ),
        AspectInterpretation(
            planet_1="Mercury", planet_2="Moon", aspect="sextile",
            title="Меркурий — Секстиль — Луна",
            description="Тёплое и чуткое общение, где логика и эмоции дополняют друг друга."
        ),
        AspectInterpretation(
            planet_1="Mercury", planet_2="Moon", aspect="square",
            title="Меркурий — Квадрат — Луна",
            description="Столкновение логики и эмоций: один хочет всё обсудить рационально, другой реагирует сердцем."
        ),
        AspectInterpretation(
            planet_1="Mercury", planet_2="Moon", aspect="opposition",
            title="Меркурий — Оппозиция — Луна",
            description="Разный язык чувств и мыслей: важно не додумывать за партнёра, а прямо спрашивать о его настроении."
        ),
    ]

    # Города для офлайн-проверки сервиса и стабильных тестов
    cities = [
        CityCache(city_query="куеда", lat="56.4267", lng="55.5942", tz_str="Asia/Yekaterinburg"),
        CityCache(city_query="менделеево", lat="56.0394", lng="37.2364", tz_str="Europe/Moscow"),
        CityCache(city_query="пермь", lat="58.0105", lng="56.2502", tz_str="Asia/Yekaterinburg"),
        CityCache(city_query="москва", lat="55.7558", lng="37.6173", tz_str="Europe/Moscow"),
        CityCache(city_query="санкт-петербург", lat="59.9343", lng="30.3351", tz_str="Europe/Moscow"),
        CityCache(city_query="новосибирск", lat="55.0084", lng="82.9357", tz_str="Asia/Novosibirsk"),
    ]

    if not db.query(AspectTemplate).first():
        db.add_all(templates + specials)
    if not db.query(CityCache).first():
        db.add_all(cities)

    db.commit()
    db.close()


if __name__ == "__main__":
    seed_data()
