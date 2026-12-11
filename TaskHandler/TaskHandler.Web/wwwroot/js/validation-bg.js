(() => {
    if (!window.jQuery || !jQuery.validator) {
        return;
    }

    const toNumberText = value => value.replace(/[\s ]/g, '').replace(',', '.');

    jQuery.validator.methods.number = function (value, element) {
        return this.optional(element) || /^-?\d+(\.\d+)?$/.test(toNumberText(value));
    };

    jQuery.validator.methods.range = function (value, element, parameters) {
        const number = Number(toNumberText(value));
        return this.optional(element) || (number >= Number(parameters[0]) && number <= Number(parameters[1]));
    };
})();
