#include <signal.h>
#include <stdio.h>
#include <stdlib.h>
#include <sys/time.h>
#include <unistd.h>

void timer_handler(int signo)
{
    if (signo == SIGALRM) {
        printf("1 second passed\n");
    }
}

int main(void)
{
    struct sigaction act;
    struct itimerval timer;

    sigemptyset(&act.sa_mask);
    act.sa_flags = 0;
    act.sa_handler = timer_handler;

    if (sigaction(SIGALRM, &act, NULL) == -1) {
        perror("sigaction");
        return 1;
    }

    timer.it_value.tv_sec = 1;
    timer.it_value.tv_usec = 0;
    timer.it_interval.tv_sec = 1;
    timer.it_interval.tv_usec = 0;

    if (setitimer(ITIMER_REAL, &timer, NULL) == -1) {
        perror("setitimer");
        return 1;
    }

    while (1) {
        pause();
    }

    return 0;
}
