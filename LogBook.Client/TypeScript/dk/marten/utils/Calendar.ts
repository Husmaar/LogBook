/**
*@namespace dk.marten.utils
*/

/**
* Klasse der laver kalender ting
* 
* @class Calendar
* @author Marten Ølgaard
* @created 13/11/2012
*@example var mwd = Calender.getMonthWeeksDays(2013, 3);
*@see <a href="/Javascript/Eksempler/dk/marten/utils/Calendar.html" target="_blank">Se eksempel</a>
*/
class CalendarDay {
    constructor(iM, d, iB, iT, a) {
        this.isMonth = iM;
        this.date = d;
        this.isBeforeToday = iB;
        this.isToday = iT;
        this.isAfterToday = !iB && !iT;
        this.isActive = a != null && d.getFullYear() == a.getFullYear() && d.getMonth() == a.getMonth() && d.getDate() == a.getDate();
    }

    toString() {
        return `Calendar.Day ${this.date.getDate()}`;
    }
}

class CalendarWeek {
    constructor() {
        this.number = NaN;
        this.days = [];
    }

    toString() {
        return `Calendar.Week ${this.number}`;
    }
}

class CalendarMonth {
    constructor(month) {
        this.number = month;
        this.year = 1970;
        this.weeks = [];
    }

    toString() {
        return `Calendar.Month ${this.number}`;
    }
}

class CalendarModule {
    constructor() {
        this.activeDay = null;
        this.Day = CalendarDay;
        this.Week = CalendarWeek;
        this.Month = CalendarMonth;
    }

    getMonthWeeksDays(y, m, a) {
        let activeDay = null;
        const today = new Date();
        today.setHours(0, 0, 0, 0);

        const month = new CalendarMonth(m);
        month.year = y;

        let monthDate = new Date(y, m, 1, 0, 0, 0);
        let week = new CalendarWeek();

        while (m === monthDate.getMonth()) {
            const date = new Date(y, monthDate.getMonth(), monthDate.getDate(), 0, 0, 0);
            const day = new CalendarDay(true, date, today > date, today.getTime() === date.getTime(), a);
            if (day.isActive) {
                activeDay = day;
            }
            week.days.push(day);
            monthDate.setDate(monthDate.getDate() + 1);

            if (monthDate.getDay() === 1) {
                month.weeks.push(week);
                week = new CalendarWeek();
            }
        }

        if (week.days.length > 0) {
            month.weeks.push(week);
        }

        let ekstraDays = 1;
        let lastIndex = month.weeks.length - 1;
        while (month.weeks[lastIndex].days.length < 7) {
            const date = new Date(monthDate);
            date.setDate(ekstraDays++);
            const day = new CalendarDay(false, date, today > date, today.getTime() === date.getTime(), a);
            if (day.isActive) {
                activeDay = day;
            }
            month.weeks[lastIndex].days.push(day);
        }

        monthDate = new Date(y, m, 1, 0, 0, 0);
        ekstraDays = 0;
        lastIndex = 0;
        while (month.weeks[lastIndex].days.length < 7) {
            const date = new Date(monthDate);
            date.setDate(ekstraDays--);
            const day = new CalendarDay(false, date, today > date, today.getTime() === date.getTime(), a);
            if (day.isActive) {
                activeDay = day;
            }
            month.weeks[lastIndex].days.unshift(day);
        }

        for (const currentWeek of month.weeks) {
            currentWeek.number = this.getWeekNumber(currentWeek.days[0].date);
        }

        this.activeDay = activeDay;
        return month;
    }

    getWeekNumber(d) {
        const date = new Date(d);
        date.setHours(0, 0, 0);
        date.setDate(date.getDate() + 4 - (date.getDay() || 7));
        const yearStart = new Date(date.getFullYear(), 0, 1);
        return Math.ceil((((date - yearStart) / 86400000) + 1) / 7);
    }

    getMonthName(date) {
        if (Object.prototype.toString.call(date) === "[object Date]") {
            const language = (typeof document !== "undefined" && document.documentElement.lang) || "da-DK";
            const name = new Intl.DateTimeFormat(language, { month: "long" }).format(date);
            return name.charAt(0).toUpperCase() + name.slice(1);
        }

        throw new Error("date er ikke et Date object");
    }

    setActiveDay(day) {
        if (this.activeDay != null) {
            this.activeDay.isActive = false;
        }
        this.activeDay = day;
        day.isActive = true;
    }
}

const Calendar = new CalendarModule();

export default Calendar;
