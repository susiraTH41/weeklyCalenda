import { createPinia } from 'pinia'
import { createApp } from 'vue'
import MasterCalendar from './calendar/MasterCalendar.vue'
import './style.css'

createApp(MasterCalendar).use(createPinia()).mount('#app')
