using Unity.Entities;

namespace WarSkylinesII.Integration
{
	internal static class WarChirpCatalog
	{
		private static readonly string[][] Messages = new string[13][]
		{
			new string[10] { "War Skylines II communications check complete.", "Hostile drone raid detected. Air defenses are tracking the formation.", "Ballistic missile warning. Seek shelter and monitor the War Room.", "Hypersonic missile warning. Interception window is extremely short.", "Enemy aircraft detected inside the city airspace.", "Air defense confirms a successful interception.", "A hostile threat penetrated the defense network.", "Strategic city infrastructure has been hit.", "Defense resupply operation has started.", "Defense resupply operation is complete." },
			new string[10] { "Test des communications de War Skylines II terminé.", "Raid de drones hostiles détecté. La défense aérienne suit la formation.", "Alerte missile balistique. Mettez-vous à l’abri et surveillez la salle de commandement.", "Alerte missile hypersonique. La fenêtre d’interception est extrêmement courte.", "Avions ennemis détectés dans l’espace aérien de la ville.", "La défense aérienne confirme une interception réussie.", "Une menace hostile a franchi le réseau de défense.", "Une infrastructure stratégique de la ville a été touchée.", "Le réapprovisionnement de la défense a commencé.", "Le réapprovisionnement de la défense est terminé." },
			new string[10] { "اكتمل اختبار اتصالات War Skylines II.", "تم رصد هجوم بطائرات مسي\u0651رة معادية. الدفاعات الجوية تتعقب التشكيل.", "تحذير من صاروخ باليستي. احتم\u0650 وتابع غرفة العمليات.", "تحذير من صاروخ فرط صوتي. مهلة الاعتراض قصيرة جدا\u064b.", "تم رصد طائرات معادية داخل المجال الجوي للمدينة.", "الدفاع الجوي يؤكد نجاح عملية الاعتراض.", "تمكن تهديد معاد\u064d من اختراق شبكة الدفاع.", "تعرضت بنية تحتية استراتيجية في المدينة لضربة.", "بدأت عملية إعادة إمداد الدفاعات.", "اكتملت عملية إعادة إمداد الدفاعات." },
			new string[10] { "Перевірку зв’язку War Skylines II завершено.", "Виявлено наліт ворожих дронів. ППО супроводжує групу.", "Попередження про балістичну ракету. Прямуйте до укриття й стежте за штабом.", "Попередження про гіперзвукову ракету. Час на перехоплення надзвичайно малий.", "У повітряному просторі міста виявлено ворожу авіацію.", "ППО підтверджує успішне перехоплення.", "Ворожа загроза прорвала мережу оборони.", "Уражено стратегічну інфраструктуру міста.", "Розпочато поповнення запасів ППО.", "Поповнення запасів ППО завершено." },
			new string[10] { "Проверка связи War Skylines II завершена.", "Обнаружен налёт вражеских беспилотников. ПВО сопровождает группу.", "Предупреждение о баллистической ракете. Проследуйте в укрытие и следите за штабом.", "Предупреждение о гиперзвуковой ракете. Окно перехвата крайне мало.", "В воздушном пространстве города обнаружена вражеская авиация.", "ПВО подтверждает успешный перехват.", "Вражеская угроза прорвала сеть обороны.", "Стратегическая инфраструктура города поражена.", "Начато пополнение запасов ПВО.", "Пополнение запасов ПВО завершено." },
			new string[10] { "War Skylines II 通信测试完成。", "侦测到敌方无人机突袭，防空系统正在跟踪编队。", "弹道导弹警报。请立即避难并关注作战室。", "高超音速导弹警报。可用拦截时间极短。", "在城市空域内侦测到敌机。", "防空系统确认成功拦截。", "敌方威胁突破了防御网络。", "城市战略基础设施遭到打击。", "防空补给行动已开始。", "防空补给行动已完成。" },
			new string[10] { "War Skylines II 통신 점검이 완료되었습니다.", "적 무인기 공습이 감지되었습니다. 방공망이 편대를 추적 중입니다.", "탄도 미사일 경보입니다. 대피소로 이동하고 작전실을 확인하십시오.", "극초음속 미사일 경보입니다. 요격 가능 시간이 매우 짧습니다.", "도시 영공에서 적 항공기가 감지되었습니다.", "방공망이 요격 성공을 확인했습니다.", "적 위협이 방어망을 돌파했습니다.", "도시의 전략 기반 시설이 타격을 받았습니다.", "방공 보급 작전이 시작되었습니다.", "방공 보급 작전이 완료되었습니다." },
			new string[10] { "Kommunikationstest von War Skylines II abgeschlossen.", "Feindlicher Drohnenangriff erkannt. Die Luftverteidigung verfolgt den Verband.", "Warnung vor ballistischer Rakete. Schutzraum aufsuchen und Lagezentrum beobachten.", "Warnung vor Hyperschallrakete. Das Abfangfenster ist extrem kurz.", "Feindliche Flugzeuge im Luftraum der Stadt erkannt.", "Luftverteidigung bestätigt erfolgreichen Abfangvorgang.", "Eine feindliche Bedrohung hat das Verteidigungsnetz durchbrochen.", "Strategische Infrastruktur der Stadt wurde getroffen.", "Nachschuboperation der Luftverteidigung hat begonnen.", "Nachschuboperation der Luftverteidigung ist abgeschlossen." },
			new string[10] { "War Skylines II iletişim kontrolü tamamlandı.", "Düşman İHA saldırısı tespit edildi. Hava savunması formasyonu takip ediyor.", "Balistik füze uyarısı. Sığınağa geçin ve Harekât Odasını izleyin.", "Hipersonik füze uyarısı. Önleme süresi son derece kısa.", "Şehir hava sahasında düşman uçakları tespit edildi.", "Hava savunması başarılı önlemeyi doğruladı.", "Düşman tehdidi savunma ağını aştı.", "Şehrin stratejik altyapısı vuruldu.", "Hava savunma ikmal operasyonu başladı.", "Hava savunma ikmal operasyonu tamamlandı." },
			new string[10] { "Prueba de comunicaciones de War Skylines II completada.", "Incursión de drones hostiles detectada. La defensa aérea sigue la formación.", "Alerta de misil balístico. Busca refugio y consulta la sala de guerra.", "Alerta de misil hipersónico. La ventana de interceptación es extremadamente corta.", "Aeronaves enemigas detectadas en el espacio aéreo de la ciudad.", "La defensa aérea confirma una interceptación exitosa.", "Una amenaza hostil ha atravesado la red defensiva.", "La infraestructura estratégica de la ciudad ha sido alcanzada.", "Ha comenzado la operación de reabastecimiento defensivo.", "La operación de reabastecimiento defensivo ha finalizado." },
			new string[10] { "Verifica delle comunicazioni di War Skylines II completata.", "Incursione di droni ostili rilevata. La difesa aerea sta seguendo la formazione.", "Allarme missile balistico. Raggiungi un rifugio e controlla la sala operativa.", "Allarme missile ipersonico. La finestra d’intercettazione è estremamente breve.", "Aerei nemici rilevati nello spazio aereo cittadino.", "La difesa aerea conferma un’intercettazione riuscita.", "Una minaccia ostile ha superato la rete difensiva.", "Le infrastrutture strategiche della città sono state colpite.", "L’operazione di rifornimento della difesa è iniziata.", "L’operazione di rifornimento della difesa è completata." },
			new string[10] { "Test łączności War Skylines II zakończony.", "Wykryto nalot wrogich dronów. Obrona przeciwlotnicza śledzi formację.", "Ostrzeżenie przed pociskiem balistycznym. Udaj się do schronu i obserwuj centrum dowodzenia.", "Ostrzeżenie przed pociskiem hipersonicznym. Okno przechwycenia jest wyjątkowo krótkie.", "W przestrzeni powietrznej miasta wykryto wrogie samoloty.", "Obrona przeciwlotnicza potwierdza skuteczne przechwycenie.", "Wrogie zagrożenie przedarło się przez sieć obrony.", "Strategiczna infrastruktura miasta została trafiona.", "Rozpoczęto operację uzupełniania zapasów obrony.", "Operacja uzupełniania zapasów obrony zakończona." },
			new string[10] { "Ο έλεγχος επικοινωνιών του War Skylines II ολοκληρώθηκε.", "Εντοπίστηκε εχθρική επιδρομή μη επανδρωμένων αεροσκαφών. Η αεράμυνα παρακολουθεί τον σχηματισμό.", "Προειδοποίηση βαλλιστικού πυραύλου. Καταφύγετε και παρακολουθείτε την αίθουσα επιχειρήσεων.", "Προειδοποίηση υπερηχητικού πυραύλου. Το περιθώριο αναχαίτισης είναι εξαιρετικά μικρό.", "Εντοπίστηκαν εχθρικά αεροσκάφη στον εναέριο χώρο της πόλης.", "Η αεράμυνα επιβεβαιώνει επιτυχή αναχαίτιση.", "Εχθρική απειλή διέσπασε το δίκτυο άμυνας.", "Η στρατηγική υποδομή της πόλης επλήγη.", "Ξεκίνησε η επιχείρηση ανεφοδιασμού της άμυνας.", "Η επιχείρηση ανεφοδιασμού της άμυνας ολοκληρώθηκε." }
		};

		private static readonly int[] VariantCursor = new int[10];

		private static readonly string[][] EnglishVariants = new string[10][]
		{
			new string[3] { "War room communications are online.", "Defense liaison reports a clear communications check.", "City command is receiving." },
			new string[3] { "Radar crews are tracking an incoming drone formation. Stay away from exposed windows.", "Drone alert: defense crews are taking their positions. Follow official shelter guidance.", "A hostile drone approach has been reported. Keep emergency routes clear." },
			new string[3] { "Ballistic missile warning. Seek shelter immediately.", "An incoming ballistic track has been confirmed. Emergency instructions remain in effect.", "Missile defense crews are responding to a ballistic threat. Remain under cover." },
			new string[3] { "Hypersonic threat warning. Shelter immediately; warning time is very short.", "A high-speed threat is approaching. Do not wait for another alert to seek cover.", "Command reports a hypersonic track. Follow emergency shelter instructions now." },
			new string[3] { "Hostile aircraft detected. Air-defense batteries are responding.", "Air raid warning: keep clear of exposed roads and rooftops.", "Radar reports hostile aircraft entering the defended sector." },
			new string[3] { "Defense command confirms a successful interception. The wider alert may still be active.", "One hostile track has been eliminated. Continue to follow official updates.", "An interceptor has neutralized a threat. Crews are scanning for further contacts." },
			new string[3] { "A hostile track has escaped interception. The incident is being assessed.", "Command reports that a threat passed through the defense network.", "A track has left the engagement picture without a confirmed interception." },
			new string[3] { "Infrastructure has been struck. Keep access routes clear for responders.", "Emergency teams are responding to damage at a strategic site.", "A strike on city infrastructure has been confirmed. Await local service updates." },
			new string[3] { "Supply crews are replenishing a defense position.", "Ammunition resupply has begun. Keep the logistics route clear.", "Defense logistics reports an active replenishment operation." },
			new string[3] { "The defense position has completed resupply.", "Fresh ammunition is in place; the resupply team is clearing the site.", "Logistics confirms replenishment is complete." }
		};

		internal static string Get(int language, WarChirpKind kind)
		{
			if (language < 0 || language >= Messages.Length)
			{
				language = 0;
			}
			int num = (int)kind;
			if (num < 0 || num >= Messages[language].Length)
			{
				num = 0;
			}
			if (language == 0)
			{
				int num2 = VariantCursor[num]++ % (EnglishVariants[num].Length + 1);
				if (num2 != 0)
				{
					return EnglishVariants[num][num2 - 1];
				}
				return Messages[0][num];
			}
			return Messages[language][num];
		}

		internal static bool TryPost(int language, WarChirpKind kind, Entity target)
		{
			return CustomChirpsBridge.TryPost(Get(language, kind), target);
		}
	}
}
