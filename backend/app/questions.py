QUESTIONS = [
    {
        "id": "logic-01", "category": "logic", "difficulty": "easy",
        "question": {"ar": "إذا كان كل الورد نباتاً، وبعض النباتات تحتاج إلى ماء يومياً، فهل نستطيع الجزم أن كل الورد يحتاج إلى ماء يومياً؟",
                     "en": "All roses are plants. Some plants need water daily. Can we conclude that all roses need water daily?"},
        "options": {"ar": ["نعم، بالتأكيد", "لا، لا تكفي المعلومات", "فقط الورد الأحمر", "فقط النباتات الصغيرة"],
                    "en": ["Yes, definitely", "No, the information is insufficient", "Only red roses", "Only small plants"]},
        "answer": 1,
        "explanation": {"ar": "المعلومة تقول إن بعض النباتات فقط تحتاج إلى الماء يومياً، ولا تحدد إن كان الورد ضمنها.",
                        "en": "The statement says only some plants need daily water; it does not establish that roses are among them."}
    },
    {
        "id": "pattern-01", "category": "numbers", "difficulty": "easy",
        "question": {"ar": "ما الرقم التالي في النمط: 2، 6، 12، 20، 30، ؟",
                     "en": "What is the next number: 2, 6, 12, 20, 30, ?"},
        "options": {"ar": ["36", "40", "42", "44"], "en": ["36", "40", "42", "44"]},
        "answer": 2,
        "explanation": {"ar": "الفروق هي 4، 6، 8، 10؛ الفرق التالي 12، وبالتالي 30 + 12 = 42.",
                        "en": "The differences are 4, 6, 8, 10; the next is 12, so 30 + 12 = 42."}
    },
    {
        "id": "memory-01", "category": "memory", "difficulty": "easy",
        "question": {"ar": "تذكّر الترتيب التالي: قمر، كتاب، مفتاح، شجرة. ما العنصر الثالث؟",
                     "en": "Remember this sequence: Moon, Book, Key, Tree. What was the third item?"},
        "options": {"ar": ["قمر", "كتاب", "مفتاح", "شجرة"], "en": ["Moon", "Book", "Key", "Tree"]},
        "answer": 2,
        "explanation": {"ar": "العنصر الثالث في التسلسل هو مفتاح.",
                        "en": "The third item in the sequence is Key."}
    },
    {
        "id": "observation-01", "category": "observation", "difficulty": "medium",
        "question": {"ar": "أي كلمة تختلف عن البقية من حيث التصنيف؟",
                     "en": "Which word belongs to a different category?"},
        "options": {"ar": ["مثلث", "مربع", "دائرة", "مكعب"], "en": ["Triangle", "Square", "Circle", "Cube"]},
        "answer": 3,
        "explanation": {"ar": "المكعب شكل ثلاثي الأبعاد، بينما البقية أشكال ثنائية الأبعاد.",
                        "en": "A cube is three-dimensional; the other shapes are two-dimensional."}
    },
    {
        "id": "math-01", "category": "numbers", "difficulty": "medium",
        "question": {"ar": "آلة تصنع 5 قطع في 5 دقائق. كم دقيقة تحتاج 10 آلات لصنع 10 قطع، إذا عملت كلها بالسرعة نفسها؟",
                     "en": "A machine makes 5 items in 5 minutes. How long do 10 identical machines need to make 10 items together?"},
        "options": {"ar": ["دقيقة واحدة", "5 دقائق", "10 دقائق", "50 دقيقة"],
                    "en": ["1 minute", "5 minutes", "10 minutes", "50 minutes"]},
        "answer": 1,
        "explanation": {"ar": "كل آلة تصنع قطعة واحدة خلال 5 دقائق؛ عشر آلات تصنع 10 قطع بالتوازي خلال 5 دقائق.",
                        "en": "Each machine makes one item in five minutes; ten machines work in parallel and finish ten items in five minutes."}
    },
    {
        "id": "creative-01", "category": "creative", "difficulty": "medium",
        "question": {"ar": "لديك كوب ماء وورقة ومشبك. ما أفضل طريقة لاختبار اتجاه الهواء دون أدوات متخصصة؟",
                     "en": "You have a cup of water, paper, and a paper clip. What is the best simple way to test wind direction?"},
        "options": {"ar": ["مراقبة حركة شريط ورقي خفيف", "عدّ قطرات الماء", "قياس وزن الكوب", "طي الورقة عدة مرات"],
                    "en": ["Observe the movement of a light paper strip", "Count water drops", "Weigh the cup", "Fold the paper repeatedly"]},
        "answer": 0,
        "explanation": {"ar": "الشريط الورقي الخفيف يتحرك مع الهواء، ويمكن ملاحظة اتجاه حركته.",
                        "en": "A light paper strip moves with the air, making its direction observable."}
    },
    {
        "id": "logic-02", "category": "logic", "difficulty": "medium",
        "question": {"ar": "سارة أطول من ليلى، وليلى أطول من نور. من الأقصر؟",
                     "en": "Sara is taller than Layla, and Layla is taller than Noor. Who is the shortest?"},
        "options": {"ar": ["سارة", "ليلى", "نور", "لا يمكن التحديد"],
                    "en": ["Sara", "Layla", "Noor", "Cannot be determined"]},
        "answer": 2,
        "explanation": {"ar": "بما أن سارة أطول من ليلى وليلى أطول من نور، فنور هي الأقصر.",
                        "en": "Since Sara is taller than Layla and Layla is taller than Noor, Noor is shortest."}
    },
    {
        "id": "general-01", "category": "general", "difficulty": "easy",
        "question": {"ar": "أي كوكب يُعرف بالكوكب الأحمر؟",
                     "en": "Which planet is known as the Red Planet?"},
        "options": {"ar": ["الزهرة", "المريخ", "المشتري", "عطارد"],
                    "en": ["Venus", "Mars", "Jupiter", "Mercury"]},
        "answer": 1,
        "explanation": {"ar": "يُعرف المريخ بالكوكب الأحمر بسبب أكاسيد الحديد على سطحه.",
                        "en": "Mars is called the Red Planet because of iron oxides on its surface."}
    },
    {
        "id": "logic-03", "category": "logic", "difficulty": "hard",
        "question": {"ar": "في سباق، تجاوزتَ صاحب المركز الثاني. ما مركزك الآن؟",
                     "en": "In a race, you overtake the person in second place. What position are you now?"},
        "options": {"ar": ["الأول", "الثاني", "الثالث", "الرابع"],
                    "en": ["First", "Second", "Third", "Fourth"]},
        "answer": 1,
        "explanation": {"ar": "أخذت مركز الشخص الذي تجاوزته، أي المركز الثاني.",
                        "en": "You take the position of the person you passed: second place."}
    },
    {
        "id": "numbers-02", "category": "numbers", "difficulty": "hard",
        "question": {"ar": "إذا كان 3 عمال ينجزون 3 مهام في 3 ساعات، فكم ساعة يحتاج 6 عمال لإنجاز 6 مهام بالمعدل نفسه؟",
                     "en": "If 3 workers complete 3 tasks in 3 hours, how many hours do 6 workers need for 6 tasks at the same rate?"},
        "options": {"ar": ["ساعة واحدة", "ساعتان", "3 ساعات", "6 ساعات"],
                    "en": ["1 hour", "2 hours", "3 hours", "6 hours"]},
        "answer": 2,
        "explanation": {"ar": "كل عامل ينجز مهمة واحدة خلال 3 ساعات؛ ستة عمال ينجزون ست مهام بالتوازي خلال 3 ساعات.",
                        "en": "Each worker completes one task in three hours; six workers complete six tasks in parallel in three hours."}
    }
]

CATEGORY_NAMES = {
    "ar": {"logic": "منطق", "numbers": "رياضيات وأنماط", "memory": "ذاكرة", "observation": "ملاحظة", "creative": "تفكير إبداعي", "general": "معلومات عامة"},
    "en": {"logic": "Logic", "numbers": "Numbers & Patterns", "memory": "Memory", "observation": "Observation", "creative": "Creative Thinking", "general": "General Knowledge"}
}
