/**
 * Util for reading different environment data
 */
class Environment {

    /**
     * Gets the name of the environment. Has to be set in the html
     */
    get name() {
        //@ts-ignore
        return window.environment;
    }

    get isDevelopment() {
        
        return this.name == "Development";
    }

    get isProduction() {
        return this.name == "Production";
    }

    get isMobile() {
        return window.innerWidth <= 767;
    }

    get isTouchDevice() {
        return ('ontouchstart' in window);
           /* ||  (navigator.maxTouchPoints > 0) );*/
    }

    get isSafari() {
        return /^((?!chrome|android).)*safari/i.test(navigator.userAgent);
    }
}
export default new Environment();